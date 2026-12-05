using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using StudioBench.Contracts;

namespace StudioBench.UI;

/// <summary>
/// Shared anti-aliased GDI+ rounded-corner path helpers.
/// </summary>
public static class RoundedDrawing
{
    public static GraphicsPath CreateRoundedRect(Rectangle bounds, int radius)
    {
        var path = new GraphicsPath();
        if (bounds.Width <= 0 || bounds.Height <= 0)
        {
            return path;
        }

        var clamped = Math.Min(radius, Math.Min(bounds.Width, bounds.Height) / 2);
        if (clamped <= 0)
        {
            path.AddRectangle(bounds);
            return path;
        }

        var d = clamped * 2;
        var arc = new Rectangle(bounds.X, bounds.Y, d, d);
        path.AddArc(arc, 180, 90);
        arc.X = bounds.Right - d;
        path.AddArc(arc, 270, 90);
        arc.Y = bounds.Bottom - d;
        path.AddArc(arc, 0, 90);
        arc.X = bounds.Left;
        path.AddArc(arc, 90, 90);
        path.CloseFigure();
        return path;
    }

    public static void FillAndDrawRounded(
        Graphics g,
        Rectangle rect,
        int radius,
        Color fill,
        Color border,
        float borderWidth = 1f)
    {
        if (rect.Width <= 2 || rect.Height <= 2)
        {
            return;
        }

        var inset = (int)Math.Ceiling(borderWidth);
        var drawRect = new Rectangle(rect.X, rect.Y, rect.Width - inset, rect.Height - inset);
        using var path = CreateRoundedRect(drawRect, radius);
        using var brush = new SolidBrush(fill);
        using var pen = new Pen(border, borderWidth);

        var prev = g.SmoothingMode;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.FillPath(brush, path);
        if (borderWidth > 0f)
        {
            g.DrawPath(pen, path);
        }
        g.SmoothingMode = prev;
    }
}

/// <summary>
/// Exception-safe studio logo import and decoding helper (<c>%LocalAppData%\StudioBench\assets\</c>).
/// </summary>
public static class LogoAssetHelper
{
    public static string GetDefaultAssetsDirectory() => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "StudioBench",
        "assets");

    public static string? CopyLogoIntoWorkspaceAssets(string sourceFilePath, string? assetsDirectory = null, IAppLogger? logger = null)
    {
        if (string.IsNullOrWhiteSpace(sourceFilePath) || !File.Exists(sourceFilePath))
        {
            return null;
        }

        var ext = Path.GetExtension(sourceFilePath).ToLowerInvariant();
        if (ext is not (".png" or ".jpg" or ".jpeg"))
        {
            return null;
        }

        var targetDir = string.IsNullOrWhiteSpace(assetsDirectory)
            ? GetDefaultAssetsDirectory()
            : Path.GetFullPath(assetsDirectory);

        try
        {
            // Verify the selected file decodes cleanly before importing it into StudioBench assets.
            using (var verifyStream = new MemoryStream(File.ReadAllBytes(sourceFilePath)))
            using (var _ = Image.FromStream(verifyStream))
            {
            }

            Directory.CreateDirectory(targetDir);
            var safeFileName = $"studio-logo-{DateTime.UtcNow:yyyyMMddHHmmssfff}{ext}";
            var destination = Path.Combine(targetDir, safeFileName);
            File.Copy(sourceFilePath, destination, overwrite: true);
            return destination;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or OutOfMemoryException)
        {
            logger?.LogWarning($"Unable to import selected studio logo cleanly ({Path.GetFileName(sourceFilePath)}): {ex.Message}");
            return null;
        }
    }

    public static Image? TryLoadNonLockingBitmap(string? path, IAppLogger? logger = null)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            return null;
        }

        try
        {
            if (!File.Exists(path))
            {
                return null;
            }

            var bytes = File.ReadAllBytes(path);
            using var stream = new MemoryStream(bytes);
            using var decoded = Image.FromStream(stream);
            return new Bitmap(decoded);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or OutOfMemoryException or ExternalException)
        {
            logger?.LogWarning($"Studio logo could not be decoded cleanly; falling back to monogram: {Path.GetFileName(path)}");
            return null;
        }
    }

    public static void PaintLogoOrMonogram(
        Graphics g,
        Rectangle rect,
        Image? loadedImage,
        string? studioName,
        CodeAnastasyaPalette palette,
        TypographyRegistry typography)
    {
        RoundedDrawing.FillAndDrawRounded(g, rect, radius: 10, fill: palette.Gray50, border: palette.ControlBorder, borderWidth: 1f);

        if (loadedImage is not null)
        {
            var inner = Rectangle.Inflate(rect, -4, -4);
            if (inner.Width > 2 && inner.Height > 2)
            {
                var scale = Math.Min((float)inner.Width / loadedImage.Width, (float)inner.Height / loadedImage.Height);
                var drawW = Math.Max(1, (int)Math.Round(loadedImage.Width * scale));
                var drawH = Math.Max(1, (int)Math.Round(loadedImage.Height * scale));
                var drawX = inner.X + ((inner.Width - drawW) / 2);
                var drawY = inner.Y + ((inner.Height - drawH) / 2);
                g.DrawImage(loadedImage, new Rectangle(drawX, drawY, drawW, drawH));
                return;
            }
        }

        var initial = string.IsNullOrWhiteSpace(studioName)
            ? "S"
            : studioName.Trim()[0].ToString().ToUpperInvariant();

        using var sf = new StringFormat
        {
            Alignment = StringAlignment.Center,
            LineAlignment = StringAlignment.Center
        };
        using var textBrush = new SolidBrush(palette.Ink);
        g.DrawString(initial, typography.Heading2, textBrush, rect, sf);
    }
}

public enum MonochromeButtonKind
{
    Primary,
    Secondary,
    InlineLink
}

/// <summary>
/// Monochrome editorial button supporting primary solid-inverted CTAs, secondary <c>ControlBorder</c> buttons,
/// and inline underlined mono actions (<c>CodeAnastasyaMinimal.md</c> §2.2 &amp; §3.3).
/// </summary>
public sealed class MonochromeButton : Button
{
    private MonochromeButtonKind _kind = MonochromeButtonKind.Secondary;
    private CodeAnastasyaPalette _palette = CodeAnastasyaPalette.CreateLight();
    private bool _hovered;

    public MonochromeButton()
    {
        FlatStyle = FlatStyle.Flat;
        FlatAppearance.BorderSize = 0;
        Cursor = Cursors.Hand;
        UseVisualStyleBackColor = false;
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
    }

    public MonochromeButtonKind Kind
    {
        get => _kind;
        set
        {
            _kind = value;
            Invalidate();
        }
    }

    public void ApplyTheme(CodeAnastasyaPalette palette, TypographyRegistry typography)
    {
        _palette = palette;
        Font = _kind == MonochromeButtonKind.InlineLink ? typography.ButtonMono : typography.ButtonText;
        Invalidate();
    }

    protected override void OnMouseEnter(EventArgs e)
    {
        _hovered = true;
        Invalidate();
        base.OnMouseEnter(e);
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        _hovered = false;
        Invalidate();
        base.OnMouseLeave(e);
    }

    protected override void OnGotFocus(EventArgs e)
    {
        Invalidate();
        base.OnGotFocus(e);
    }

    protected override void OnLostFocus(EventArgs e)
    {
        Invalidate();
        base.OnLostFocus(e);
    }

    protected override void OnPaint(PaintEventArgs pevent)
    {
        var g = pevent.Graphics;
        g.Clear(Parent?.BackColor ?? _palette.Background);

        if (_kind == MonochromeButtonKind.InlineLink)
        {
            var fg = Enabled ? (_hovered || Focused ? _palette.Ink : _palette.Gray500) : _palette.TextMuted;
            TextRenderer.DrawText(
                g,
                Text,
                Font,
                ClientRectangle,
                fg,
                TextFormatFlags.VerticalCenter | TextFormatFlags.HorizontalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);

            var textSize = TextRenderer.MeasureText(g, Text, Font, ClientRectangle.Size, TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
            var underlineAlpha = _hovered || Focused ? 1.0f : 0.25f;
            var underlineY = ((Height + textSize.Height) / 2) + 1;
            var lineLeft = Math.Max(4, (Width - textSize.Width) / 2);
            var lineRight = Math.Min(Width - 4, lineLeft + textSize.Width);
            if (lineRight > lineLeft && underlineY < Height - 1)
            {
                using var pen = new Pen(CodeAnastasyaPalette.WithAlpha(fg, underlineAlpha), 1f);
                g.DrawLine(pen, lineLeft, underlineY, lineRight, underlineY);
            }
            return;
        }

        Color fill;
        Color border;
        Color textColor;

        if (_kind == MonochromeButtonKind.Primary)
        {
            fill = Enabled ? _palette.PrimaryActionBack : _palette.Gray200;
            border = Focused ? _palette.ControlBorder : fill;
            textColor = Enabled ? _palette.PrimaryActionFore : _palette.TextMuted;
        }
        else
        {
            fill = _hovered ? _palette.Gray50 : _palette.Background;
            border = Focused ? _palette.Ink : _palette.ControlBorder;
            textColor = Enabled ? _palette.Ink : _palette.TextMuted;
        }

        RoundedDrawing.FillAndDrawRounded(g, ClientRectangle, radius: 8, fill: fill, border: border, borderWidth: 1f);
        TextRenderer.DrawText(
            g,
            Text,
            Font,
            ClientRectangle,
            textColor,
            TextFormatFlags.VerticalCenter | TextFormatFlags.HorizontalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
    }
}

/// <summary>
/// Minimal <c>6px</c>-radius input container with uppercase micro-label, <c>ControlBorder → Ink</c> border states,
/// and inline validation message synced to <see cref="MonochromeErrorProvider"/>.
/// </summary>
public sealed class MonochromeInputField : UserControl
{
    private readonly Label _titleLabel = new();
    private readonly Panel _boxHost = new();
    private readonly TextBox _textBox = new();
    private readonly Label _errorLabel = new();
    private CodeAnastasyaPalette _palette = CodeAnastasyaPalette.CreateLight();
    private MonochromeErrorProvider? _errorProvider;
    private string? _errorMessage;

    public MonochromeInputField()
    {
        AutoSize = false;
        Margin = new Padding(0, 0, 0, 12);
        // Reserve a 22px right gutter so ErrorProvider's 16x16 icon beside _boxHost never clips.
        Padding = new Padding(0, 0, 22, 0);

        _titleLabel.Dock = DockStyle.Top;
        _titleLabel.Height = 16;
        _titleLabel.TextAlign = ContentAlignment.BottomLeft;
        _titleLabel.Padding = new Padding(0, 0, 0, 2);

        _boxHost.Dock = DockStyle.Top;
        _boxHost.Height = 36;
        _boxHost.Padding = new Padding(10, 8, 10, 8);

        _textBox.BorderStyle = BorderStyle.None;
        _textBox.Dock = DockStyle.Fill;
        _textBox.Enter += (_, _) => _boxHost.Invalidate();
        _textBox.Leave += (_, _) => _boxHost.Invalidate();
        _textBox.TextChanged += (_, e) => InputTextChanged?.Invoke(this, e);

        _boxHost.Paint += OnBoxHostPaint;
        _boxHost.Click += (_, _) => _textBox.Focus();
        _boxHost.Controls.Add(_textBox);

        _errorLabel.Dock = DockStyle.Top;
        _errorLabel.Height = 16;
        _errorLabel.Visible = false;
        _errorLabel.TextAlign = ContentAlignment.BottomLeft;
        _errorLabel.Padding = new Padding(2, 2, 0, 0);

        Controls.Add(_errorLabel);
        Controls.Add(_boxHost);
        Controls.Add(_titleLabel);

        Height = 52;
    }

    public event EventHandler? InputTextChanged;

    public string FieldLabel
    {
        get => _titleLabel.Text;
        set => _titleLabel.Text = value.ToUpperInvariant();
    }

    public string Value
    {
        get => _textBox.Text;
        set => _textBox.Text = value ?? string.Empty;
    }

    public string PlaceholderText
    {
        get => _textBox.PlaceholderText;
        set => _textBox.PlaceholderText = value;
    }

    public bool IsMultiline
    {
        get => _textBox.Multiline;
        set
        {
            _textBox.Multiline = value;
            _textBox.AcceptsReturn = value;
            _textBox.ScrollBars = value ? ScrollBars.Vertical : ScrollBars.None;
            _boxHost.Height = value ? 76 : 36;
            UpdateTotalHeight();
        }
    }

    public bool IsReadOnly
    {
        get => _textBox.ReadOnly;
        set => _textBox.ReadOnly = value;
    }

    public int MaxInputLength
    {
        get => _textBox.MaxLength;
        set => _textBox.MaxLength = value;
    }

    public TextBox InnerTextBox => _textBox;

    public bool HasError => !string.IsNullOrEmpty(_errorMessage);

    public string? ErrorMessage => _errorMessage;

    public void AttachErrorProvider(MonochromeErrorProvider errorProvider)
    {
        _errorProvider = errorProvider;
        _errorProvider.Inner.SetIconPadding(_boxHost, 4);
    }

    public void SetError(string? message)
    {
        _errorMessage = string.IsNullOrWhiteSpace(message) ? null : message.Trim();
        _errorLabel.Visible = _errorMessage is not null;
        _errorLabel.Text = _errorMessage is not null ? $"! {_errorMessage.ToUpperInvariant()}" : string.Empty;
        _errorProvider?.SetError(_boxHost, _errorMessage);
        UpdateTotalHeight();
        _boxHost.Invalidate();
    }

    public void ClearError() => SetError(null);

    public void FocusInput() => _textBox.Focus();

    public void ApplyTheme(CodeAnastasyaPalette palette, TypographyRegistry typography)
    {
        _palette = palette;
        BackColor = palette.Background;
        _titleLabel.Font = typography.MicroLabel;
        _titleLabel.ForeColor = palette.TextMuted;
        _titleLabel.BackColor = palette.Background;

        _boxHost.BackColor = palette.Background;
        _textBox.Font = typography.InputMono;
        _textBox.BackColor = _textBox.ReadOnly ? palette.Gray100 : palette.Gray50;
        _textBox.ForeColor = palette.Ink;

        _titleLabel.Height = Math.Max(16, typography.MicroLabel.Height + 4);
        _errorLabel.Font = typography.MicroLabel;
        _errorLabel.ForeColor = palette.Ink;
        _errorLabel.BackColor = palette.Background;
        _errorLabel.Height = Math.Max(16, typography.MicroLabel.Height + 4);

        _boxHost.Height = IsMultiline
            ? Math.Max(76, (_textBox.PreferredHeight * 3) + 18)
            : Math.Max(34, _textBox.PreferredHeight + 16);
        UpdateTotalHeight();

        _boxHost.Invalidate();
    }

    private void UpdateTotalHeight()
    {
        Height = _titleLabel.Height + _boxHost.Height + (_errorLabel.Visible ? _errorLabel.Height : 0);
    }

    private void OnBoxHostPaint(object? sender, PaintEventArgs e)
    {
        var fill = _textBox.ReadOnly ? _palette.Gray100 : _palette.Gray50;
        var border = (_textBox.Focused || HasError) ? _palette.Ink : _palette.ControlBorder;
        RoundedDrawing.FillAndDrawRounded(e.Graphics, _boxHost.ClientRectangle, radius: 6, fill: fill, border: border, borderWidth: 1f);
    }
}

public enum StatusBadgeVariant
{
    ClientActive,
    ClientArchived,
    CriticalAlert,
    InvoiceVoid,
    Neutral
}

/// <summary>
/// Fully rounded capsule pill label obeying WCAG 2.1 AA contrast and reduced-motion dot rules.
/// </summary>
public sealed class StatusPillLabel : Control
{
    private readonly System.Windows.Forms.Timer _pulseTimer = new() { Interval = 120 };
    private CodeAnastasyaPalette _palette = CodeAnastasyaPalette.CreateLight();
    private StatusBadgeVariant _variant = StatusBadgeVariant.Neutral;
    private bool _reducedMotion;
    private float _dotAlpha = 1f;
    private int _tickCount;

    public StatusPillLabel()
    {
        Height = 22;
        Width = 92;
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
        _pulseTimer.Tick += (_, _) =>
        {
            _tickCount = (_tickCount + 1) % 15;
            var phase = MathF.Sin((_tickCount / 15f) * MathF.PI * 2f);
            _dotAlpha = 0.25f + (0.75f * ((phase + 1f) * 0.5f));
            Invalidate();
        };
    }

    public StatusBadgeVariant Variant
    {
        get => _variant;
        set
        {
            _variant = value;
            UpdateTimerState();
            Invalidate();
        }
    }

    public void ApplyTheme(CodeAnastasyaPalette palette, TypographyRegistry typography, bool reducedMotion)
    {
        _palette = palette;
        _reducedMotion = reducedMotion;
        Font = _variant == StatusBadgeVariant.CriticalAlert ? typography.MicroLabelBold : typography.MicroLabel;
        UpdateTimerState();
        Invalidate();
    }

    private void UpdateTimerState()
    {
        var shouldPulse = Visible && _variant == StatusBadgeVariant.CriticalAlert && !_reducedMotion && !DesignMode;
        if (shouldPulse && !_pulseTimer.Enabled)
        {
            _pulseTimer.Start();
        }
        else if (!shouldPulse && _pulseTimer.Enabled)
        {
            _pulseTimer.Stop();
            _dotAlpha = 1f;
        }
    }

    protected override void OnVisibleChanged(EventArgs e)
    {
        base.OnVisibleChanged(e);
        UpdateTimerState();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(Parent?.BackColor ?? _palette.Background);

        var (fill, border, textColor, borderWidth) = _variant switch
        {
            StatusBadgeVariant.ClientActive => (_palette.Background, _palette.ControlBorder, _palette.Ink, 1f),
            StatusBadgeVariant.ClientArchived => (_palette.Gray50, _palette.Gray200, _palette.TextMuted, 1f),
            StatusBadgeVariant.CriticalAlert => (_palette.Background, _palette.Ink, _palette.Ink, 2f),
            StatusBadgeVariant.InvoiceVoid => (_palette.Background, _palette.Gray200, _palette.TextMuted, 1f),
            _ => (_palette.Background, _palette.Gray200, _palette.TextMuted, 1f)
        };

        var radius = Math.Max(4, Height / 2);
        RoundedDrawing.FillAndDrawRounded(g, ClientRectangle, radius, fill, border, borderWidth);

        var textRect = ClientRectangle;
        if (_variant is StatusBadgeVariant.ClientActive or StatusBadgeVariant.CriticalAlert)
        {
            var dotColor = _variant == StatusBadgeVariant.CriticalAlert
                ? CodeAnastasyaPalette.WithAlpha(textColor, _dotAlpha)
                : textColor;
            using var dotBrush = new SolidBrush(dotColor);
            var prev = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.FillEllipse(dotBrush, 9f, (Height - 5f) / 2f, 5f, 5f);
            g.SmoothingMode = prev;

            textRect = new Rectangle(16, 0, Math.Max(1, Width - 20), Height);
        }

        Font? strikeFont = null;
        var drawFont = Font;
        if (_variant == StatusBadgeVariant.InvoiceVoid && Font is not null)
        {
            strikeFont = new Font(Font, Font.Style | FontStyle.Strikeout);
            drawFont = strikeFont;
        }

        try
        {
            TextRenderer.DrawText(
                g,
                Text.ToUpperInvariant(),
                drawFont,
                textRect,
                textColor,
                TextFormatFlags.VerticalCenter | TextFormatFlags.HorizontalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
        }
        finally
        {
            strikeFont?.Dispose();
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _pulseTimer.Stop();
            _pulseTimer.Dispose();
        }
        base.Dispose(disposing);
    }
}

/// <summary>
/// Configures WinForms <see cref="DataGridView"/> chrome for hairline <c>CodeAnastasyaMinimal.md</c> §6.3.B tables.
/// </summary>
public static class HairlineGridStyler
{
    [DllImport("uxtheme.dll", CharSet = CharSet.Unicode)]
    private static extern int SetWindowTheme(nint hWnd, string pszSubAppName, string? pszSubIdList);

    public static void Apply(DataGridView grid, CodeAnastasyaPalette palette, TypographyRegistry typography)
    {
        ArgumentNullException.ThrowIfNull(grid);
        ArgumentNullException.ThrowIfNull(palette);
        ArgumentNullException.ThrowIfNull(typography);

        grid.BorderStyle = BorderStyle.None;
        grid.BackgroundColor = palette.Background;
        grid.GridColor = palette.Gray200;
        grid.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
        grid.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.Single;
        grid.EnableHeadersVisualStyles = false;
        grid.RowHeadersVisible = false;
        grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        grid.MultiSelect = false;
        grid.AllowUserToAddRows = false;
        grid.AllowUserToDeleteRows = false;
        grid.AllowUserToResizeRows = false;
        grid.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
        grid.ColumnHeadersHeight = 36;
        grid.RowTemplate.Height = 44;

        grid.ColumnHeadersDefaultCellStyle = new DataGridViewCellStyle
        {
            BackColor = palette.Background,
            ForeColor = palette.TextMuted,
            SelectionBackColor = palette.Background,
            SelectionForeColor = palette.TextMuted,
            Font = typography.MicroLabel,
            Padding = new Padding(8, 0, 8, 0),
            Alignment = DataGridViewContentAlignment.MiddleLeft
        };

        grid.DefaultCellStyle = new DataGridViewCellStyle
        {
            BackColor = palette.Background,
            ForeColor = palette.Ink,
            SelectionBackColor = palette.SelectedRowBack,
            SelectionForeColor = palette.SelectedRowFore,
            Font = typography.BodyUI,
            Padding = new Padding(8, 4, 8, 4)
        };

        grid.AlternatingRowsDefaultCellStyle = new DataGridViewCellStyle(grid.DefaultCellStyle);

        if (grid.IsHandleCreated)
        {
            try
            {
                _ = SetWindowTheme(grid.Handle, palette.IsDark && !palette.IsHighContrast ? "DarkMode_Explorer" : "Explorer", null);
            }
            catch (DllNotFoundException)
            {
                // Ignore cleanly on non-standard hosts.
            }
            catch (EntryPointNotFoundException)
            {
            }
        }
    }
}

/// <summary>
/// Compact monochrome toggle pill button for multi-status filtering in workspace views.
/// </summary>
public sealed class MonochromeFilterPill : Button
{
    private readonly string _label;
    private readonly Action _onClick;
    private CodeAnastasyaPalette _palette = CodeAnastasyaPalette.CreateLight();
    private TypographyRegistry? _typography;
    private bool _selected;
    private bool _hovered;

    public MonochromeFilterPill(string label, Action onClick)
    {
        _label = label;
        _onClick = onClick;
        Text = label;
        AccessibleName = $"{label} filter";
        AccessibleDescription = "Filter option";
        AutoSize = false;
        Height = 26;
        Width = Math.Max(54, (label.Length * 7) + 22);
        Margin = new Padding(0, 0, 6, 4);
        FlatStyle = FlatStyle.Flat;
        FlatAppearance.BorderSize = 0;
        Cursor = Cursors.Hand;
        UseVisualStyleBackColor = false;
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
    }

    public void SetSelected(bool selected)
    {
        _selected = selected;
        AccessibleDescription = _selected ? "Selected filter" : "Filter option";
        if (_typography is not null)
        {
            Font = _selected ? _typography.MicroLabelBold : _typography.MicroLabel;
            UpdatePillDimensions(_typography);
        }
        Invalidate();
    }

    public void ApplyTheme(CodeAnastasyaPalette palette, TypographyRegistry typography)
    {
        _palette = palette;
        _typography = typography;
        Font = _selected ? typography.MicroLabelBold : typography.MicroLabel;
        UpdatePillDimensions(typography);
        Invalidate();
    }

    private void UpdatePillDimensions(TypographyRegistry typography)
    {
        var measured = TextRenderer.MeasureText(
            _label,
            typography.MicroLabelBold,
            new Size(int.MaxValue, int.MaxValue),
            TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
        Width = Math.Max(54, measured.Width + 24);
        Height = Math.Max(26, typography.MicroLabelBold.Height + 12);
    }

    protected override void OnGotFocus(EventArgs e)
    {
        Invalidate();
        base.OnGotFocus(e);
    }

    protected override void OnLostFocus(EventArgs e)
    {
        Invalidate();
        base.OnLostFocus(e);
    }

    protected override void OnMouseEnter(EventArgs e)
    {
        _hovered = true;
        Invalidate();
        base.OnMouseEnter(e);
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        _hovered = false;
        Invalidate();
        base.OnMouseLeave(e);
    }

    protected override void OnClick(EventArgs e)
    {
        _onClick();
        base.OnClick(e);
    }

    protected override void OnPaint(PaintEventArgs pevent)
    {
        var g = pevent.Graphics;
        g.Clear(Parent?.BackColor ?? _palette.Background);

        var fill = _selected ? _palette.Gray100 : (_hovered ? _palette.Gray50 : _palette.Background);
        var border = _selected || Focused ? _palette.Ink : _palette.ControlBorder;
        var borderWidth = Focused ? 2f : 1f;
        var fg = _selected || _hovered ? _palette.Ink : _palette.TextMuted;
        RoundedDrawing.FillAndDrawRounded(g, ClientRectangle, Math.Max(4, Height / 2), fill, border, borderWidth);

        TextRenderer.DrawText(
            g,
            _label,
            Font,
            ClientRectangle,
            fg,
            TextFormatFlags.VerticalCenter | TextFormatFlags.HorizontalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
    }
}
