using Microsoft.ML.OnnxRuntime;
using Microsoft.ML.OnnxRuntime.Tensors;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;
using SixLabors.ImageSharp.Processing;

namespace IdPhotoCsharp;

/// <summary>
/// 基于 ONNX Runtime 的 birefnet-general 人像抠图。
/// 模型权重复用 Python 端已下载的 idphoto-server/.u2net/birefnet-general.onnx。
/// </summary>
public sealed class MattingService : IDisposable
{
    private readonly InferenceSession _session;
    private readonly int _inputSize = 1024;

    public MattingService(string modelPath)
    {
        // 默认走 DirectML（Radeon 780M 核显加速）。
        // birefnet 的某些算子在 DML 的 fused-node 优化下会执行失败，
        // 因此必须关闭图优化（ORT_DISABLE_ALL）才能让每个算子单独下发到 GPU。
        // 若设置环境变量 IDPHOTO_CPU=1，则退回纯 CPU + 全图优化（对本模型反而更快更稳）。
        bool useCpu = !string.IsNullOrEmpty(Environment.GetEnvironmentVariable("IDPHOTO_CPU"));

        var options = new Microsoft.ML.OnnxRuntime.SessionOptions();
        if (useCpu)
        {
            options.AppendExecutionProvider_CPU();
            _session = new InferenceSession(modelPath, options);
            Console.WriteLine("[onnx] CPU provider (full graph optimization)");
        }
        else
        {
            options.AppendExecutionProvider_DML(0);   // adapter 0 = Radeon 780M
            options.AppendExecutionProvider_CPU();     // 兜底
            options.GraphOptimizationLevel = Microsoft.ML.OnnxRuntime.GraphOptimizationLevel.ORT_DISABLE_ALL;
            _session = new InferenceSession(modelPath, options);
            Console.WriteLine("[onnx] DirectML provider (adapter 0 = Radeon 780M), graph optimization disabled");
        }
    }

    /// <summary>
    /// 输入人像，输出带透明通道（RGBA）的抠图结果，尺寸与原图一致。
    /// </summary>
    public Image<Rgba32> RemoveBackground(Image<Rgb24> source)
    {
        int ow = source.Width, oh = source.Height;

        // 1) 预处理：缩放到 1024×1024，归一化到 [0,1]，排布为 NCHW
        float[] input = new float[1 * 3 * _inputSize * _inputSize];
        using var resized = source.Clone(ctx => ctx.Resize(_inputSize, _inputSize));
        resized.ProcessPixelRows(accessor =>
        {
            for (int y = 0; y < _inputSize; y++)
            {
                var row = accessor.GetRowSpan(y);
                for (int x = 0; x < _inputSize; x++)
                {
                    int idx = y * _inputSize + x;
                    input[idx] = row[x].R / 255f;                       // R
                    input[_inputSize * _inputSize + idx] = row[x].G / 255f; // G
                    input[2 * _inputSize * _inputSize + idx] = row[x].B / 255f; // B
                }
            }
        });

        // 2) 推理
        var tensor = new DenseTensor<float>(input, new[] { 1, 3, _inputSize, _inputSize });
        var inputs = new List<NamedOnnxValue>
        {
            NamedOnnxValue.CreateFromTensor(_session.InputNames[0], tensor)
        };
        using var run = _session.Run(inputs);
        var outTensor = run[0].AsTensor<float>(); // shape: 1×1×1024×1024

        // 3) 后处理：sigmoid → resize 回原图尺寸 → 作为 alpha
        // birefnet 输出单通道 mask，需采样回 (ow, oh)
        float Sigmoid(float x) => 1f / (1f + MathF.Exp(-x));

        using var maskImg = new Image<L8>(ow, oh);
        // 双线性采样 mask
        for (int y = 0; y < oh; y++)
        {
            float sy = (y + 0.5f) / oh * _inputSize - 0.5f;
            int y0 = (int)MathF.Floor(sy);
            int y1 = Math.Min(y0 + 1, _inputSize - 1);
            float ty = sy - y0;
            y0 = Math.Max(0, y0);
            for (int x = 0; x < ow; x++)
            {
                float sx = (x + 0.5f) / ow * _inputSize - 0.5f;
                int x0 = (int)MathF.Floor(sx);
                int x1 = Math.Min(x0 + 1, _inputSize - 1);
                float tx = sx - x0;
                x0 = Math.Max(0, x0);

                float v00 = Sigmoid(outTensor[0, 0, y0, x0]);
                float v01 = Sigmoid(outTensor[0, 0, y0, x1]);
                float v10 = Sigmoid(outTensor[0, 0, y1, x0]);
                float v11 = Sigmoid(outTensor[0, 0, y1, x1]);
                float v = v00 * (1 - tx) * (1 - ty) + v01 * tx * (1 - ty)
                        + v10 * (1 - tx) * ty + v11 * tx * ty;
                maskImg[x, y] = new L8((byte)Math.Clamp(v * 255f, 0, 255));
            }
        }

        // 4) 合成透明前景：alpha = mask
        // 先把 source / mask 像素拷到普通数组（ref struct 不能跨 lambda 传递）
        var rgb = new byte[ow * oh * 3];
        source.ProcessPixelRows(accessor =>
        {
            for (int y = 0; y < oh; y++)
            {
                var row = accessor.GetRowSpan(y);
                for (int x = 0; x < ow; x++)
                {
                    int i = (y * ow + x) * 3;
                    rgb[i] = row[x].R;
                    rgb[i + 1] = row[x].G;
                    rgb[i + 2] = row[x].B;
                }
            }
        });
        var alpha = new byte[ow * oh];
        maskImg.ProcessPixelRows(accessor =>
        {
            for (int y = 0; y < oh; y++)
            {
                var row = accessor.GetRowSpan(y);
                for (int x = 0; x < ow; x++)
                    alpha[y * ow + x] = row[x].PackedValue;
            }
        });

        var result = new Image<Rgba32>(ow, oh);
        result.ProcessPixelRows(accessor =>
        {
            for (int y = 0; y < oh; y++)
            {
                var row = accessor.GetRowSpan(y);
                for (int x = 0; x < ow; x++)
                {
                    int i = (y * ow + x) * 3;
                    row[x] = new Rgba32(rgb[i], rgb[i + 1], rgb[i + 2], alpha[y * ow + x]);
                }
            }
        });

        return result;
    }

    public void Dispose() => _session.Dispose();
}
