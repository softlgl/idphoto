using IdPhotoCsharp;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddCors();
var app = builder.Build();

// 跨域（本地 H5 调试用，与 Python 端一致）
app.UseCors(p => p.AllowAnyOrigin().AllowAnyMethod().AllowAnyHeader());

// 模型路径：复用 Python 端已下载的 birefnet-general.onnx
var modelPath = Path.GetFullPath(Path.Combine(
    AppContext.BaseDirectory, "..", "..", "..", "..",
    "idphoto-server", ".u2net", "birefnet-general.onnx"));
if (!File.Exists(modelPath))
{
    // 兜底：同目录下的模型
    var alt = Path.Combine(AppContext.BaseDirectory, "birefnet-general.onnx");
    if (File.Exists(alt)) modelPath = alt;
}
Console.WriteLine($"[model] using: {modelPath}");

var outDir = Path.Combine(AppContext.BaseDirectory, "outputs");
Directory.CreateDirectory(outDir);

using var matting = new MattingService(modelPath);

// 静态目录：通过 /files/xxx 暴露结果图
app.UseStaticFiles(new StaticFileOptions
{
    FileProvider = new Microsoft.Extensions.FileProviders.PhysicalFileProvider(outDir),
    RequestPath = "/files"
});

// POST /idphoto  multipart/form-data: file, size, color, copies
app.MapPost("/idphoto", async (HttpRequest req) =>
{
    // 解析表单
    if (!req.HasFormContentType)
        return Results.BadRequest(new { status = "error", msg = "需要 multipart/form-data" });

    var form = await req.ReadFormAsync();
    var file = form.Files["file"];
    if (file is null || file.Length == 0)
        return Results.BadRequest(new { status = "error", msg = "缺少 file" });

    var size = form["size"].ToString() is { Length: > 0 } s ? s : "一寸";
    var color = form["color"].ToString() is { Length: > 0 } c ? c : "蓝色";
    int copies = int.TryParse(form["copies"].ToString(), out var cp) ? cp : 4;

    if (!Compose.Sizes.ContainsKey(size))
        return Results.BadRequest(new { status = "error", msg = $"未知规格：{size}" });
    if (!Compose.Colors.ContainsKey(color))
        return Results.BadRequest(new { status = "error", msg = $"未知底色：{color}" });
    if (copies < 1) copies = 1;

    await using var stream = file.OpenReadStream();
    using var src = await Image.LoadAsync<Rgb24>(stream);

    // ① 抠图
    using var person = matting.RemoveBackground(src);

    var uid = Guid.NewGuid().ToString("N")[..8];
    var cutPath = Path.Combine(outDir, $"{uid}_cutout.png");
    await person.SaveAsPngAsync(cutPath);

    // ② 标准证件照
    using var std = Compose.MakeStandard(person, size, color);
    var stdPath = Path.Combine(outDir, $"{uid}_std.jpg");
    await std.SaveAsJpegAsync(stdPath, new SixLabors.ImageSharp.Formats.Jpeg.JpegEncoder { Quality = 95 });

    // ③ 六寸排版
    using var layout = Compose.MakeLayout(std, copies);
    var layoutPath = Path.Combine(outDir, $"{uid}_layout.jpg");
    await layout.SaveAsJpegAsync(layoutPath, new SixLabors.ImageSharp.Formats.Jpeg.JpegEncoder { Quality = 95 });

    return Results.Ok(new
    {
        status = "ok",
        cutout = $"/files/{uid}_cutout.png",
        standard = $"/files/{uid}_std.jpg",
        layout = $"/files/{uid}_layout.jpg",
        count = copies
    });
});

app.Run("http://0.0.0.0:8080");
