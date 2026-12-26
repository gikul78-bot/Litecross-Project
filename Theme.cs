using System.Drawing.Drawing2D;

namespace LiteCross;

internal static class Theme
{
    public static readonly Color Bg = Color.FromArgb(13, 15, 19);
    public static readonly Color SidebarBg = Color.FromArgb(10, 12, 16);
    public static readonly Color TopBarBg = Color.FromArgb(15, 18, 23);
    public static readonly Color Surface = Color.FromArgb(21, 24, 32);
    public static readonly Color SurfaceHover = Color.FromArgb(28, 32, 42);
    public static readonly Color SurfaceLight = Color.FromArgb(33, 38, 50);
    public static readonly Color Border = Color.FromArgb(34, 39, 50);
    public static readonly Color BorderLight = Color.FromArgb(52, 59, 75);
    public static readonly Color Text = Color.FromArgb(240, 243, 248);
    public static readonly Color TextMuted = Color.FromArgb(138, 146, 163);
    public static readonly Color TextDim = Color.FromArgb(95, 103, 120);
    public static readonly Color Accent = Color.FromArgb(255, 138, 31);
    public static readonly Color AccentHover = Color.FromArgb(255, 158, 66);
    public static readonly Color AccentDark = Color.FromArgb(120, 62, 14);
    public static readonly Color Danger = Color.FromArgb(239, 83, 80);
    public static readonly Color Green = Color.FromArgb(61, 255, 139);

    public static readonly Font FontRegular = new("Segoe UI", 9.5f, FontStyle.Regular);
    public static readonly Font FontMedium = new("Segoe UI Semibold", 9.5f, FontStyle.Regular);
    public static readonly Font FontSmall = new("Segoe UI", 8.5f, FontStyle.Regular);
    public static readonly Font FontTiny = new("Segoe UI", 8f, FontStyle.Regular);
    public static readonly Font FontBold = new("Segoe UI", 10f, FontStyle.Bold);
    public static readonly Font FontTitle = new("Segoe UI", 16f, FontStyle.Bold);
    public static readonly Font FontHero = new("Segoe UI", 17f, FontStyle.Bold);
    public static readonly Font FontLogo = new("Segoe UI", 12.5f, FontStyle.Bold);

    public static GraphicsPath RoundedRect(RectangleF bounds, float radius)
    {
        var path = new GraphicsPath();
        float r = Math.Min(radius, Math.Min(bounds.Width, bounds.Height) / 2f);
        if (r <= 0.5f)
        {
            path.AddRectangle(bounds);
            return path;
        }

        float d = r * 2f;
        path.AddArc(bounds.X, bounds.Y, d, d, 180, 90);
        path.AddArc(bounds.Right - d, bounds.Y, d, d, 270, 90);
        path.AddArc(bounds.Right - d, bounds.Bottom - d, d, d, 0, 90);
        path.AddArc(bounds.X, bounds.Bottom - d, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }

    public static Color ParseColor(string? hex, Color fallback)
    {
        try
        {
            if (!string.IsNullOrWhiteSpace(hex))
            {
                var c = ColorTranslator.FromHtml(hex!.Trim());
                return Color.FromArgb(255, c.R, c.G, c.B);
            }
        }
        catch
        {
            // ignore
        }

        return fallback;
    }

    public static string NormalizeHex(string? hex, string fallback)
    {
        try
        {
            if (!string.IsNullOrWhiteSpace(hex))
            {
                var c = ColorTranslator.FromHtml(hex!.Trim());
                return $"#{c.R:X2}{c.G:X2}{c.B:X2}";
            }
        }
        catch
        {
            // ignore
        }

        return fallback;
    }

    public static string ToHex(Color c) => $"#{c.R:X2}{c.G:X2}{c.B:X2}";

    public static Color WithAlpha(Color c, int alpha) =>
        Color.FromArgb(Math.Clamp(alpha, 0, 255), c.R, c.G, c.B);

    public static Color Blend(Color a, Color b, float t)
    {
        t = Math.Clamp(t, 0f, 1f);
        return Color.FromArgb(
            (int)Math.Round(a.A + (b.A - a.A) * t),
            (int)Math.Round(a.R + (b.R - a.R) * t),
            (int)Math.Round(a.G + (b.G - a.G) * t),
            (int)Math.Round(a.B + (b.B - a.B) * t));
    }

    public static Color ContrastText(Color bg)
    {
        double lum = 0.299 * bg.R + 0.587 * bg.G + 0.114 * bg.B;
        return lum > 150 ? Color.FromArgb(18, 20, 24) : Color.White;
    }
}
