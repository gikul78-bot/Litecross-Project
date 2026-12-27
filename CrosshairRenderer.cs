using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Globalization;

namespace LiteCross;

public static class CrosshairRenderer
{
    private static readonly Dictionary<string, Bitmap?> ImageCache = new(StringComparer.OrdinalIgnoreCase);
    private static readonly Dictionary<string, PixelGrid?> PixelCache = new(StringComparer.Ordinal);

    private sealed class PixelGrid
    {
        public int Width;
        public int Height;
        /// <summary>Цвет пикселя (0xRRGGBB) или -1 для прозрачного; построчно, Width × Height.</summary>
        public int[] Cells = Array.Empty<int>();
    }

    // Геометрия стиля Blocks («Recoil Crosshair») в логических пикселях, как на скриншоте.
    private static readonly RectangleF[] BlockRects =
    {
        new(-5.5f, -67f, 19f, 34f),   // верхний вертикальный блок
        new(-10.5f, 36f, 17f, 29f),   // нижний блок
        new(-50.5f, 10f, 34f, 17f),   // левый блок
        new(16.5f, 10f, 34f, 17f)     // правый блок
    };

    public static float GetLogicalExtent(CrosshairProfile p)
    {
        float t = p.Thickness;
        float gap = p.Gap;
        float len = p.Length;
        float dot = p.DotSize;
        float half;

        switch (p.Style)
        {
            case CrosshairStyle.X:
                half = (gap + len) * 0.70710678f + t / 2f;
                break;
            case CrosshairStyle.Circle:
                half = gap + len + t / 2f;
                break;
            case CrosshairStyle.Dot:
                half = Math.Max(dot, t) / 2f;
                break;
            case CrosshairStyle.CrossCore:
                half = gap + len + t / 2f;
                break;
            case CrosshairStyle.DashedRing:
                half = gap + len + Math.Max(t, 2f) / 2f;
                break;
            case CrosshairStyle.Chevron:
                half = Math.Max((gap + len) * 0.70710678f + t / 2f, dot / 2f);
                break;
            case CrosshairStyle.DiscCross:
                half = Math.Max(dot / 2f, gap + len + t / 2f);
                break;
            case CrosshairStyle.DashCross:
                half = Math.Max(gap + 0.5f + dot / 2f, len / 2f) + t / 2f;
                break;
            case CrosshairStyle.Blocks:
                half = 67f + Math.Max(1, p.Thickness) * 1.5f + 2f;
                break;
            case CrosshairStyle.Image:
                var img = GetImage(p.ImageKey);
                half = img != null ? Math.Max(img.Width, img.Height) / 2f : 12f;
                break;
            case CrosshairStyle.Pixel:
                var grid = GetPixelGrid(p.PixelData);
                half = grid != null ? Math.Max(grid.Width, grid.Height) / 2f : 12f;
                break;
            default:
                half = gap + len + t / 2f;
                break;
        }

        if (p.Style is CrosshairStyle.Cross or CrosshairStyle.TShape or CrosshairStyle.X or CrosshairStyle.Circle
            or CrosshairStyle.CrossCore or CrosshairStyle.DashedRing or CrosshairStyle.DashCross && dot > 0)
        {
            half = Math.Max(half, dot / 2f);
        }

        return half + p.OutlineThickness + 2f;
    }

    public static void Draw(Graphics g, CrosshairProfile p, float cx, float cy, float scale)
    {
        var state = g.Save();
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.PixelOffsetMode = PixelOffsetMode.HighQuality;

        int alpha = (int)Math.Round(Math.Clamp(p.Opacity, 0, 100) * 2.55);
        Color main = Theme.WithAlpha(Theme.ParseColor(p.ColorHex, Theme.Green), alpha);
        Color outline = Theme.WithAlpha(Theme.ParseColor(p.OutlineColorHex, Color.Black), alpha);
        Color second = string.IsNullOrWhiteSpace(p.DotColorHex)
            ? main
            : Theme.WithAlpha(Theme.ParseColor(p.DotColorHex, Color.White), alpha);

        float t = Math.Max(1f, p.Thickness * scale);
        float o = Math.Max(0f, p.OutlineThickness * scale);
        float gap = p.Gap * scale;
        float len = p.Length * scale;
        float dot = p.DotSize * scale;

        switch (p.Style)
        {
            case CrosshairStyle.Cross:
                DrawCrossArms(g, main, outline, cx, cy, t, len, gap, o, true, true, true, true);
                break;
            case CrosshairStyle.TShape:
                DrawCrossArms(g, main, outline, cx, cy, t, len, gap, o, true, true, false, true);
                break;
            case CrosshairStyle.X:
                DrawX(g, main, outline, cx, cy, t, len, gap, o);
                break;
            case CrosshairStyle.Circle:
                DrawRing(g, main, outline, cx, cy, gap + len, t, o, 0f, 360f);
                break;
            case CrosshairStyle.CrossCore:
                DrawCrossCore(g, main, outline, second, cx, cy, t, len, gap, o, p.OutlineThickness > 0);
                break;
            case CrosshairStyle.DashedRing:
                DrawDashedRing(g, main, outline, cx, cy, gap + len, t, o);
                break;
            case CrosshairStyle.Chevron:
                DrawChevron(g, main, cx, cy, t, len, gap, dot);
                break;
            case CrosshairStyle.DiscCross:
                DrawDiscCross(g, main, second, cx, cy, dot, t, len, gap, alpha);
                break;
            case CrosshairStyle.DashCross:
                DrawDashCross(g, main, outline, cx, cy, t, len, gap, dot, o);
                break;
            case CrosshairStyle.Blocks:
                DrawBlocks(g, main, cx, cy, scale, Math.Max(1f, p.Thickness * scale), alpha);
                break;
            case CrosshairStyle.Image:
                DrawImage(g, p.ImageKey, cx, cy, scale, alpha);
                break;
            case CrosshairStyle.Pixel:
                DrawPixels(g, p.PixelData, cx, cy, scale, alpha);
                break;
        }

        if (p.Style == CrosshairStyle.Dot)
        {
            float d = Math.Max(p.DotSize, p.Thickness) * scale;
            DrawDot(g, cx, cy, d, o, main, outline);
        }
        else if (p.DotSize > 0 && p.Style is CrosshairStyle.Cross or CrosshairStyle.TShape or CrosshairStyle.X
                 or CrosshairStyle.Circle or CrosshairStyle.DashedRing)
        {
            DrawDot(g, cx, cy, dot, o, second, outline);
        }

        g.Restore(state);
    }

    private static void DrawCrossArms(Graphics g, Color main, Color outline, float cx, float cy, float t, float len, float gap, float o,
        bool left, bool right, bool up, bool down)
    {
        if (len <= 0f) return;
        if (o > 0f) FillCross(g, outline, cx, cy, t, len, gap, o, left, right, up, down);
        FillCross(g, main, cx, cy, t, len, gap, 0f, left, right, up, down);
    }

    /// <summary>Рисует плечи креста прямоугольниками — с плоскими (не закруглёнными) концами, как в Crosshair X.</summary>
    private static void FillCross(Graphics g, Color color, float cx, float cy, float t, float len, float gap, float expand,
        bool left, bool right, bool up, bool down)
    {
        if (len <= 0f) return;
        float ht = t / 2f + expand;
        float w = len + expand * 2f;
        using var b = new SolidBrush(color);
        if (left) g.FillRectangle(b, cx - gap - len - expand, cy - ht, w, ht * 2f);
        if (right) g.FillRectangle(b, cx + gap - expand, cy - ht, w, ht * 2f);
        if (up) g.FillRectangle(b, cx - ht, cy - gap - len - expand, ht * 2f, w);
        if (down) g.FillRectangle(b, cx - ht, cy + gap - expand, ht * 2f, w);
    }

    private static void DrawX(Graphics g, Color main, Color outline, float cx, float cy, float t, float len, float gap, float o)
    {
        if (len <= 0f) return;
        const float k = 0.70710678f;
        float d = (gap + len) * k;
        float dg = gap * k;
        var segs = new[]
        {
            (new PointF(cx - d, cy - d), new PointF(cx - dg, cy - dg)),
            (new PointF(cx + dg, cy - dg), new PointF(cx + d, cy - d)),
            (new PointF(cx - d, cy + d), new PointF(cx - dg, cy + dg)),
            (new PointF(cx + dg, cy + dg), new PointF(cx + d, cy + d))
        };

        if (o > 0f)
        {
            using var op = MakePen(outline, t + o * 2f);
            foreach (var s in segs) g.DrawLine(op, s.Item1, s.Item2);
        }

        using var mp = MakePen(main, t);
        foreach (var s in segs) g.DrawLine(mp, s.Item1, s.Item2);
    }

    private static void DrawCrossCore(Graphics g, Color main, Color outline, Color core, float cx, float cy, float t, float len, float gap, float o,
        bool hasOuterOutline)
    {
        if (len <= 0f) return;
        if (o > 0f) FillCross(g, outline, cx, cy, t, len, gap, o, true, true, true, true);
        FillCross(g, main, cx, cy, t, len, gap, 0f, true, true, true, true);

        // Внутренняя «сердцевина»: у MrSavage / Rezon ay / DIG Khanada — светлая с зазором в центре,
        // у «Белого креста с тенью» — тёмная полоса насквозь.
        float coreT = Math.Max(1f, t * 0.45f);
        float coreGap = hasOuterOutline ? gap : gap + t * 0.3f;
        float coreLen = Math.Max(0.5f, hasOuterOutline ? len : len * 0.75f);
        FillCross(g, core, cx, cy, coreT, coreLen, coreGap, 0f, true, true, true, true);
    }

    private static void DrawRing(Graphics g, Color color, Color outline, float cx, float cy, float radius, float t, float o,
        float startAngle, float sweep)
    {
        if (radius <= 0f) return;
        var rect = new RectangleF(cx - radius, cy - radius, radius * 2f, radius * 2f);

        if (sweep >= 360f)
        {
            if (o > 0f)
            {
                using var op = MakePen(outline, t + o * 2f);
                g.DrawEllipse(op, rect);
            }

            using var mp = MakePen(color, t);
            g.DrawEllipse(mp, rect);
        }
        else
        {
            if (o > 0f)
            {
                using var op = MakePen(outline, t + o * 2f);
                g.DrawArc(op, rect, startAngle, sweep);
            }

            using var mp = MakePen(color, t);
            g.DrawArc(mp, rect, startAngle, sweep);
        }
    }

    private static void DrawDashedRing(Graphics g, Color main, Color outline, float cx, float cy, float radius, float t, float o)
    {
        const float sweep = 34f;
        for (int i = 0; i < 4; i++)
        {
            float start = 45f + i * 90f - sweep / 2f;
            DrawRing(g, main, outline, cx, cy, radius, t, o, start, sweep);
        }
    }

    private static void DrawChevron(Graphics g, Color main, float cx, float cy, float t, float len, float gap, float dot)
    {
        const float k = 0.70710678f;
        float x1 = gap, y1 = gap;
        float x2 = gap + len * k, y2 = gap + len * k;
        using (var pen = MakePen(main, t))
        {
            g.DrawLine(pen, cx - x1, cy + y1, cx - x2, cy + y2);
            g.DrawLine(pen, cx + x1, cy + y1, cx + x2, cy + y2);
        }

        DrawDot(g, cx, cy, Math.Max(dot, 1f), 0f, main, main);
    }

    private static void DrawDiscCross(Graphics g, Color main, Color crossColor, float cx, float cy, float discDiameter, float t,
        float len, float gap, int alpha)
    {
        float r = discDiameter / 2f;
        if (r > 0f) DrawGlowDisc(g, cx, cy, r, main, 0.42f, alpha);
        if (len > 0f) FillCross(g, crossColor, cx, cy, t, len, gap, 0f, true, true, true, true);
    }

    /// <summary>Мягко светящийся диск: плотное ядро и плавное затухание к краю (как у FORTNITE AIMBOT / Fortnite aim).</summary>
    private static void DrawGlowDisc(Graphics g, float cx, float cy, float radius, Color color, float solidFraction, int alpha)
    {
        const int steps = 24;
        float prevC = 0f;
        for (int i = steps; i >= 1; i--)
        {
            float f = i / (float)steps;
            float c = f <= solidFraction ? 1f : 1f - (f - solidFraction) / (1f - solidFraction);
            float a = c >= 1f ? 1f : 1f - (1f - c) / Math.Max(0.0001f, 1f - prevC);
            prevC = c;
            int pa = (int)Math.Round(Math.Clamp(a, 0f, 1f) * alpha);
            if (pa <= 0) continue;
            float rr = radius * f;
            using var b = new SolidBrush(Color.FromArgb(pa, color.R, color.G, color.B));
            g.FillEllipse(b, cx - rr, cy - rr, rr * 2f, rr * 2f);
        }
    }

    private static void DrawDashCross(Graphics g, Color main, Color outline, float cx, float cy, float t, float len, float gap, float dot, float o)
    {
        float off = gap + 0.5f;
        float block = dot;
        float barW = t;
        float barH = len;

        if (o > 0f)
        {
            using var ob = new SolidBrush(outline);
            g.FillRectangle(ob, cx - barW / 2f - o, cy - barH / 2f - o, barW + o * 2f, barH + o * 2f);
            g.FillRectangle(ob, cx - off - block / 2f - o, cy - block / 2f - o, block + o * 2f, block + o * 2f);
            g.FillRectangle(ob, cx + off - block / 2f - o, cy - block / 2f - o, block + o * 2f, block + o * 2f);
        }

        using var mb = new SolidBrush(main);
        g.FillRectangle(mb, cx - barW / 2f, cy - barH / 2f, barW, barH);
        g.FillRectangle(mb, cx - off - block / 2f, cy - block / 2f, block, block);
        g.FillRectangle(mb, cx + off - block / 2f, cy - block / 2f, block, block);
    }

    private static void DrawBlocks(Graphics g, Color main, float cx, float cy, float scale, float border, int alpha)
    {
        Color glow = Color.FromArgb((int)Math.Round(alpha * 0.45f), 0, 34, 34);
        Color edge = Color.FromArgb(alpha, 0, 74, 74);

        foreach (var r in BlockRects)
        {
            float x = cx + r.X * scale, y = cy + r.Y * scale, w = r.Width * scale, h = r.Height * scale;

            using (var glowPath = Theme.RoundedRect(new RectangleF(x - border * 2.4f, y - border * 2.4f, w + border * 4.8f, h + border * 4.8f), 10f * scale))
            using (var gb = new SolidBrush(glow)) g.FillPath(gb, glowPath);

            using (var edgePath = Theme.RoundedRect(new RectangleF(x - border, y - border, w + border * 2f, h + border * 2f), 5f * scale))
            using (var eb = new SolidBrush(edge)) g.FillPath(eb, edgePath);

            using (var fillPath = Theme.RoundedRect(new RectangleF(x, y, w, h), 2.5f * scale))
            using (var fb = new SolidBrush(main)) g.FillPath(fb, fillPath);
        }
    }

    private static void DrawImage(Graphics g, string? key, float cx, float cy, float scale, int alpha)
    {
        var img = GetImage(key);
        if (img == null) return;

        var dest = new RectangleF(cx - img.Width * scale / 2f, cy - img.Height * scale / 2f, img.Width * scale, img.Height * scale);
        var oldInterp = g.InterpolationMode;
        var oldOffset = g.PixelOffsetMode;
        g.InterpolationMode = scale >= 1f ? InterpolationMode.NearestNeighbor : InterpolationMode.HighQualityBicubic;
        g.PixelOffsetMode = scale >= 1f ? PixelOffsetMode.Half : PixelOffsetMode.HighQuality;

        if (alpha >= 255)
        {
            g.DrawImage(img, dest);
        }
        else
        {
            using var ia = new ImageAttributes();
            var cm = new ColorMatrix { Matrix33 = alpha / 255f };
            ia.SetColorMatrix(cm);
            g.DrawImage(img, Rectangle.Round(dest), 0, 0, img.Width, img.Height, GraphicsUnit.Pixel, ia);
        }

        g.InterpolationMode = oldInterp;
        g.PixelOffsetMode = oldOffset;
    }

    /// <summary>Рисует пиксель-арт квадратами scale×scale: при scale = 1 получается точная копия матрицы пикселей.</summary>
    private static void DrawPixels(Graphics g, string? data, float cx, float cy, float scale, int alpha)
    {
        var grid = GetPixelGrid(data);
        if (grid == null) return;

        var oldSmoothing = g.SmoothingMode;
        var oldOffset = g.PixelOffsetMode;
        g.SmoothingMode = SmoothingMode.None;
        g.PixelOffsetMode = PixelOffsetMode.Half;

        float s = Math.Max(0.05f, scale);
        float left = (float)Math.Round(cx - grid.Width * s / 2f);
        float top = (float)Math.Round(cy - grid.Height * s / 2f);
        using var brush = new SolidBrush(Color.FromArgb(alpha, 255, 255, 255));
        for (int y = 0; y < grid.Height; y++)
        {
            for (int x = 0; x < grid.Width; x++)
            {
                int rgb = grid.Cells[y * grid.Width + x];
                if (rgb < 0) continue;
                brush.Color = Color.FromArgb(alpha, (rgb >> 16) & 0xFF, (rgb >> 8) & 0xFF, rgb & 0xFF);
                g.FillRectangle(brush, left + x * s, top + y * s, s, s);
            }
        }

        g.SmoothingMode = oldSmoothing;
        g.PixelOffsetMode = oldOffset;
    }

    private static PixelGrid? GetPixelGrid(string? data)
    {
        if (string.IsNullOrWhiteSpace(data)) return null;
        if (PixelCache.TryGetValue(data!, out var cached)) return cached;

        PixelGrid? grid = null;
        try
        {
            string[] rows = data!.Split('/');
            int width = 0;
            foreach (string row in rows)
            {
                string[] parts = row.Split(' ');
                width = Math.Max(width, parts.Length);
            }

            if (width > 0 && rows.Length > 0)
            {
                grid = new PixelGrid { Width = width, Height = rows.Length, Cells = new int[width * rows.Length] };
                for (int y = 0; y < rows.Length; y++)
                {
                    string[] parts = rows[y].Split(' ');
                    for (int x = 0; x < width; x++)
                    {
                        int rgb = -1;
                        if (x < parts.Length)
                        {
                            string c = parts[x].Trim();
                            if (c.Length == 6 && int.TryParse(c, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out int v))
                            {
                                rgb = v & 0xFFFFFF;
                            }
                        }

                        grid.Cells[y * width + x] = rgb;
                    }
                }
            }
        }
        catch
        {
            grid = null;
        }

        PixelCache[data!] = grid;
        return grid;
    }

    private static Bitmap? GetImage(string? key)
    {
        if (string.IsNullOrWhiteSpace(key)) return null;
        if (ImageCache.TryGetValue(key!, out var cached)) return cached;

        Bitmap? bmp = null;
        try
        {
            var asm = typeof(CrosshairRenderer).Assembly;
            string? resName = asm.GetManifestResourceNames()
                .FirstOrDefault(n => n.EndsWith("Images." + key + ".png", StringComparison.OrdinalIgnoreCase));
            if (resName != null)
            {
                using var stream = asm.GetManifestResourceStream(resName);
                if (stream != null)
                {
                    using var tmp = new Bitmap(stream);
                    bmp = tmp.Clone(new Rectangle(0, 0, tmp.Width, tmp.Height), PixelFormat.Format32bppPArgb);
                }
            }
        }
        catch
        {
            bmp = null;
        }

        ImageCache[key!] = bmp;
        return bmp;
    }

    private static Pen MakePen(Color color, float width) => new(color, width)
    {
        StartCap = LineCap.Flat,
        EndCap = LineCap.Flat,
        LineJoin = LineJoin.Miter,
        MiterLimit = 2f
    };

    private static void DrawDot(Graphics g, float cx, float cy, float diameter, float outline, Color main, Color outlineColor)
    {
        if (diameter <= 0f) return;

        if (outline > 0f)
        {
            float od = diameter + outline * 2f;
            using var ob = new SolidBrush(outlineColor);
            g.FillEllipse(ob, cx - od / 2f, cy - od / 2f, od, od);
        }

        using var mb = new SolidBrush(main);
        g.FillEllipse(mb, cx - diameter / 2f, cy - diameter / 2f, diameter, diameter);
    }
}
