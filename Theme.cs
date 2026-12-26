using System.Drawing.Drawing2D;

namespace LiteCross;

internal static class Theme
{
    // Windows 11, dark theme: neutral greys and one system accent instead of
    // blue-tinted surfaces, orange glow and web-style marketing colours.
    public static readonly Color Bg = Color.FromArgb(32, 32, 32);
    public static readonly Color SidebarBg = Color.FromArgb(28, 28, 28);
    public static readonly Color TopBarBg = Color.FromArgb(32, 32, 32);
    public static readonly Color Surface = Color.FromArgb(43, 43, 43);
    public static readonly Color SurfaceHover = Color.FromArgb(51, 51, 51);
    public static readonly Color SurfaceLight = Color.FromArgb(59, 59, 59);
    public static readonly Color Border = Color.FromArgb(52, 52, 52);
    public static readonly Color BorderLight = Color.FromArgb(74, 74, 74);
    public static readonly Color Text = Color.FromArgb(243, 243, 243);
    public static readonly Color TextMuted = Color.FromArgb(165, 165, 165);
    public static readonly Color TextDim = Color.FromArgb(124, 124, 124);
    public static readonly Color Accent = Color.FromArgb(96, 205, 255);
    public static readonly Color AccentHover = Color.FromArgb(126, 217, 255);
    public static readonly Color AccentDark = Color.FromArgb(24, 62, 84);
    public static readonly Color Danger = Color.FromArgb(255, 118, 118);
    public static readonly Color Green = Color.FromArgb(108, 203, 95);
    public static readonly Color PreviewBg = Color.FromArgb(24, 24, 24);

    public static readonly Font FontRegular = new("Segoe UI", 9.5f, FontStyle.Regular);
    public static readonly Font FontMedium = new("Segoe UI Semibold", 9.5f, FontStyle.Regular);
    public static readonly Font FontSmall = new("Segoe UI", 8.5f, FontStyle.Regular);
    public static readonly Font FontTiny = new("Segoe UI", 8f, FontStyle.Regular);
    public static readonly Font FontBold = new("Segoe UI Semibold", 10f, FontStyle.Regular);
    public static readonly Font FontTitle = new("Segoe UI Semibold", 16f, FontStyle.Regular);
    public static readonly Font FontLogo = new("Segoe UI Semibold", 12f, FontStyle.Regular);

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
