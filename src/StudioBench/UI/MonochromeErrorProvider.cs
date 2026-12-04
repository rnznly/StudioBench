using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace StudioBench.UI;

/// <summary>
/// Wraps WinForms <see cref="ErrorProvider"/> with a crisp <c>16 × 16</c> monochrome <c>!</c> badge
/// (<c>ErrorBlinkStyle.NeverBlink</c>) matching <c>CodeAnastasyaMinimal.md</c> §6.3.D.
/// </summary>
public sealed class MonochromeErrorProvider : IDisposable
{
    private readonly ErrorProvider _inner = new()
    {
        BlinkStyle = ErrorBlinkStyle.NeverBlink
    };

    private Icon? _currentIcon;
    private nint _currentHIcon;
    private bool _disposed;

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool DestroyIcon(nint hIcon);

    public ErrorProvider Inner => _inner;

    public void ApplyTheme(CodeAnastasyaPalette palette)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        ArgumentNullException.ThrowIfNull(palette);

        var (icon, handle) = CreateMonochromeIcon(palette);
        var oldIcon = _currentIcon;
        var oldHandle = _currentHIcon;

        _currentIcon = icon;
        _currentHIcon = handle;
        _inner.Icon = icon;

        oldIcon?.Dispose();
        if (oldHandle != 0)
        {
            _ = DestroyIcon(oldHandle);
        }
    }

    public void SetError(Control control, string? message)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        ArgumentNullException.ThrowIfNull(control);
        _inner.SetError(control, string.IsNullOrWhiteSpace(message) ? string.Empty : message.Trim());
    }

    public void Clear()
    {
        if (!_disposed)
        {
            _inner.Clear();
        }
    }

    private static (Icon Icon, nint Handle) CreateMonochromeIcon(CodeAnastasyaPalette palette)
    {
        using var bmp = new Bitmap(16, 16);
        using (var g = Graphics.FromImage(bmp))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Color.Transparent);

            using var fill = new SolidBrush(palette.Ink);
            g.FillEllipse(fill, 1, 1, 13, 13);

            using var glyph = new SolidBrush(palette.Background);
            g.FillRectangle(glyph, 7.1f, 3.8f, 1.8f, 5.4f);
            g.FillEllipse(glyph, 7.0f, 10.4f, 2.0f, 2.0f);
        }

        var handle = bmp.GetHicon();
        using var temp = Icon.FromHandle(handle);
        return ((Icon)temp.Clone(), handle);
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        _inner.Dispose();
        _currentIcon?.Dispose();
        _currentIcon = null;

        if (_currentHIcon != 0)
        {
            _ = DestroyIcon(_currentHIcon);
            _currentHIcon = 0;
        }
    }
}
