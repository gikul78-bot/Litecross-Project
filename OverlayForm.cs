using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace LiteCross;

/// <summary>
/// Внешний оверлей: отдельное прозрачное окно поверх всех окон.
/// Не внедряется в игру, не читает память, не перехватывает мышь и клавиатуру.
/// </summary>
public sealed class OverlayForm : Form
{
    private const int WS_EX_TOOLWINDOW = 0x00000080;
    private const int WS_EX_TRANSPARENT = 0x00000020;
    private const int WS_EX_LAYERED = 0x00080000;
    private const int WS_EX_NOACTIVATE = 0x08000000;

    private CrosshairProfile? _profile;
    private Bitmap? _bitmap;
    private bool _visible;

    public OverlayForm()
    {
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.Manual;
        TopMost = true;
        MinimizeBox = false;
        MaximizeBox = false;
        ControlBox = false;
        Text = "LiteCrossOverlay";
        BackColor = Color.Black;
        Size = new Size(64, 64);
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
    }

    protected override bool ShowWithoutActivation => true;

    protected override CreateParams CreateParams
    {
        get
        {
            var cp = base.CreateParams;
            cp.ExStyle |= WS_EX_TOOLWINDOW | WS_EX_TRANSPARENT | WS_EX_LAYERED | WS_EX_NOACTIVATE;
            return cp;
        }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        // Рисуем только через UpdateLayeredWindow.
    }

    protected override void OnPaintBackground(PaintEventArgs e)
    {
    }

    public void SetProfile(CrosshairProfile? profile)
    {
        _profile = profile;
        if (_visible && IsHandleCreated) UpdateOverlay();
    }

    public void SetOverlayVisible(bool visible)
    {
        _visible = visible;
        if (visible)
        {
            if (!IsHandleCreated) _ = Handle;
            UpdateOverlay();
            if (!Visible) Show();
        }
        else if (Visible)
        {
            Hide();
        }
    }

    private void UpdateOverlay()
    {
        if (_profile == null || !IsHandleCreated) return;

        var screen = Screen.AllScreens.FirstOrDefault(s => s.DeviceName == _profile.MonitorDeviceName)
                     ?? Screen.PrimaryScreen;
        if (screen == null) return;

        IntPtr screenDc = IntPtr.Zero;
        IntPtr memDc = IntPtr.Zero;
        IntPtr hBitmap = IntPtr.Zero;
        IntPtr oldObject = IntPtr.Zero;
        Bitmap? newBitmap = null;

        try
        {
            var bounds = screen.Bounds;
            float dpi = Native.GetMonitorScale(bounds);

            float logicalExtent = CrosshairRenderer.GetLogicalExtent(_profile) + 4f;
            int half = (int)Math.Ceiling(logicalExtent * dpi) + 4;
            int size = Math.Max(64, half * 2);

            var center = new Point(
                (int)Math.Round(bounds.X + bounds.Width / 2.0 + _profile.OffsetX * dpi),
                (int)Math.Round(bounds.Y + bounds.Height / 2.0 + _profile.OffsetY * dpi));
            int x = center.X - size / 2;
            int y = center.Y - size / 2;

            newBitmap = new Bitmap(size, size, PixelFormat.Format32bppPArgb);
            using (var g = Graphics.FromImage(newBitmap))
            {
                g.Clear(Color.Transparent);
                CrosshairRenderer.Draw(g, _profile, size / 2f, size / 2f, dpi);
            }

            screenDc = Native.GetDC(IntPtr.Zero);
            if (screenDc == IntPtr.Zero)
            {
                Diagnostics.LogMessage("OverlayForm.UpdateOverlay", "GetDC(IntPtr.Zero) вернул 0");
                return;
            }

            memDc = Native.CreateCompatibleDC(screenDc);
            if (memDc == IntPtr.Zero)
            {
                Diagnostics.LogMessage("OverlayForm.UpdateOverlay", "CreateCompatibleDC вернул 0");
                return;
            }

            hBitmap = newBitmap.GetHbitmap(Color.FromArgb(0));
            if (hBitmap == IntPtr.Zero)
            {
                Diagnostics.LogMessage("OverlayForm.UpdateOverlay", "Bitmap.GetHbitmap вернул 0");
                return;
            }

            oldObject = Native.SelectObject(memDc, hBitmap);

            var dst = new Native.POINT { X = x, Y = y };
            var src = new Native.POINT { X = 0, Y = 0 };
            var sz = new Native.SIZE { cx = size, cy = size };
            var blend = new Native.BLENDFUNCTION
            {
                BlendOp = Native.AC_SRC_OVER,
                BlendFlags = 0,
                SourceConstantAlpha = 255,
                AlphaFormat = Native.AC_SRC_ALPHA
            };

            if (!Native.UpdateLayeredWindow(
                    Handle, screenDc, ref dst, ref sz, memDc, ref src, 0, ref blend, Native.ULW_ALPHA))
            {
                Diagnostics.LogMessage(
                    "OverlayForm.UpdateOverlay",
                    "UpdateLayeredWindow завершился с ошибкой, код Win32: " + Marshal.GetLastWin32Error());
                return;
            }

            var oldBitmap = _bitmap;
            _bitmap = newBitmap;
            newBitmap = null; // владение перешло к полю _bitmap
            oldBitmap?.Dispose();
        }
        catch (Exception ex)
        {
            Diagnostics.LogError("OverlayForm.UpdateOverlay", ex);
        }
        finally
        {
            if (memDc != IntPtr.Zero && oldObject != IntPtr.Zero) Native.SelectObject(memDc, oldObject);
            if (hBitmap != IntPtr.Zero) Native.DeleteObject(hBitmap);
            if (memDc != IntPtr.Zero) Native.DeleteDC(memDc);
            if (screenDc != IntPtr.Zero) Native.ReleaseDC(IntPtr.Zero, screenDc);
            newBitmap?.Dispose();
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _bitmap?.Dispose();
            _bitmap = null;
        }

        base.Dispose(disposing);
    }
}
