# idphoto-csharp（C# 版证件照服务端）

用 ASP.NET Core + ONNX Runtime + ImageSharp 复刻 Python 版 `idphoto-server` 的全部逻辑。
**模型直接复用** Python 端已下载的 `idphoto-server/.u2net/birefnet-general.onnx`，无需重新下载。

## 技术栈
- `Microsoft.ML.OnnxRuntime` —— 加载 birefnet-general.onnx 做抠图推理（纯 CPU；核显可改 DmlExecutionProvider）
- `SixLabors.ImageSharp` —— 抠图后处理、换底色、规格缩放、六寸排版
- ASP.NET Core Web API —— 暴露与原 Python 端完全一致的 `POST /idphoto`

## 接口（与 Python 版一致，前端 index.vue 零改动）
```
POST /idphoto   multipart/form-data
  file    : 人像图片
  size    : 一寸 | 大一寸 | 二寸 | 小二寸
  color   : 白色 | 蓝色 | 红色
  copies  : 排版张数（默认 4）
返回 JSON: { status, cutout, standard, layout, count }
结果图通过 /files/xxx 静态访问
```

## 运行
```powershell
cd idphoto-csharp
dotnet run -c Release
# 浏览器打开 http://localhost:8080  （可选：访问前端的 5173 端口）
```
前端 `idphoto-app` 的 `BASE = http://{hostname}:8080` 已自动指向本服务。

## 文件
- `Inference.cs` —— 模型加载 + 抠图后处理（sigmoid → 双线性采样 mask → 合成 RGBA）
- `Compose.cs`  —— 换底色 / 规格尺寸 / 六寸排版
- `Program.cs`  —— Web API + 静态文件 + CORS

## 已知差异 / 注意
- birefnet 输出是单通道 mask，后处理为 sigmoid + resize 回原图，与 rembg 行为一致。

## 执行后端（DirectML / CPU）
默认走 **DirectML**（AMD Radeon 780M 核显加速），依赖 `Microsoft.ML.OnnxRuntime.DirectML`。
注意：birefnet 的部分算子在 DML 的算子融合（fused-node）下执行会崩溃，因此必须关闭图优化
（`ORT_DISABLE_ALL`）让每个算子单独下发 GPU。此模式下首次推理含 GPU 编译开销（约 15~18s），
warm-up 后约 5~6s/张。

对本模型，纯 CPU（全图优化）实际更快更稳。如需切换，设置环境变量后启动：
```powershell
$env:IDPHOTO_CPU="1"; dotnet run -c Release   # 纯 CPU + 全优化
```
不设该变量则为 DirectML 模式。

## 切换到 NVIDIA GPU（可选）
若换 N 卡，把包换成 `Microsoft.ML.OnnxRuntime.Gpu`，并把 provider 改为 `AppendExecutionProvider_CUDA(0)`
（CUDA 对 birefnet 支持更好，通常无需关闭图优化）。
