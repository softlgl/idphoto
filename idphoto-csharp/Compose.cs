using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;
using SixLabors.ImageSharp.Processing;

namespace IdPhotoCsharp;

public static class Compose
{
    public const int Dpi = 300;
    public const int SheetW = 1800; // 六寸 152mm @300dpi
    public const int SheetH = 1200; // 六寸 102mm @300dpi
    private const int Gap = 10;

    public static readonly Dictionary<string, (int mmW, int mmH)> Sizes = new()
    {
        ["一寸"] = (25, 35),
        ["大一寸"] = (33, 48),
        ["二寸"] = (35, 49),
        ["小二寸"] = (35, 45),
    };

    public static readonly Dictionary<string, (byte r, byte g, byte b)> Colors = new()
    {
        ["白色"] = (255, 255, 255),
        ["蓝色"] = (67, 142, 219),
        ["红色"] = (255, 0, 0),
    };

    private static int Mm2Px(int mm) => (int)Math.Round(mm / 25.4 * Dpi);

    /// <summary>
    /// 把透明人像合成标准证件照（换底色 + 缩放到规格尺寸，头顶留 3%）。
    /// </summary>
    public static Image<Rgb24> MakeStandard(Image<Rgba32> person, string size, string color)
    {
        var (cr, cg, cb) = Colors[color];
        int w = Mm2Px(Sizes[size].mmW);
        int h = Mm2Px(Sizes[size].mmH);

        var canvas = new Image<Rgb24>(w, h, new Rgb24(cr, cg, cb));
        // 人像占高度 90%
        float scale = (h * 0.9f) / person.Height;
        int nw = Math.Max(1, (int)(person.Width * scale));
        int nh = Math.Max(1, (int)(person.Height * scale));
        using var scaled = person.Clone(ctx => ctx.Resize(nw, nh, KnownResamplers.Lanczos3));
        int x = (w - nw) / 2;
        int y = (int)(h * 0.03);
        canvas.Mutate(ctx => ctx.DrawImage(scaled, new Point(x, y), 1f));
        return canvas;
    }

    /// <summary>
    /// 把标准证件照排版到六寸相纸：动态列数，单张尽量大，整体居中。
    /// </summary>
    public static Image<Rgb24> MakeLayout(Image<Rgb24> std, int copies)
    {
        if (copies < 1) copies = 1;
        int w = std.Width, h = std.Height;

        int maxCols = Math.Max(1, (SheetW + Gap) / (w + Gap));
        int bestCols = 1;
        float bestScale = 0f;
        for (int c = 1; c <= maxCols; c++)
        {
            int r = (copies + c - 1) / c;
            float sw = (float)SheetW / (c * w + (c - 1) * Gap);
            float sh = (float)SheetH / (r * h + (r - 1) * Gap);
            float scale = Math.Min(1f, Math.Min(sw, sh)) * 0.98f; // 只缩小不放大
            if (scale > bestScale) { bestScale = scale; bestCols = c; }
        }

        int cols = bestCols;
        int rows = (copies + cols - 1) / cols;
        int nw = Math.Max(1, (int)(w * bestScale));
        int nh = Math.Max(1, (int)(h * bestScale));
        int ngap = Math.Max(1, (int)(Gap * bestScale));

        using var cell = std.Clone(ctx => ctx.Resize(nw, nh, KnownResamplers.Lanczos3));

        var sheet = new Image<Rgb24>(SheetW, SheetH, new Rgb24(255, 255, 255));
        int totalW = cols * nw + (cols - 1) * ngap;
        int totalH = rows * nh + (rows - 1) * ngap;
        int x0 = (SheetW - totalW) / 2;
        int y0 = (SheetH - totalH) / 2;
        for (int i = 0; i < copies; i++)
        {
            int r = i / cols;
            int c = i % cols;
            sheet.Mutate(ctx => ctx.DrawImage(cell, new Point(x0 + c * (nw + ngap), y0 + r * (nh + ngap)), 1f));
        }
        return sheet;
    }
}
