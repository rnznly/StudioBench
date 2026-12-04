using System.Drawing;
using System.Windows.Forms;
using StudioBench.UI;

namespace StudioBench.Forms.Views;

/// <summary>
/// Monochrome placeholder view for <c>projects</c> (<c>Ctrl+3</c>) and <c>invoices</c> (<c>Ctrl+4</c>)
/// during P2C, preserving navigation and Dashboard drill-down preset routing until Phase 3.
/// </summary>
public sealed class Phase3PlaceholderView : UserControl, IThemeableView
{
    private readonly string _viewTitle;
    private readonly string _sectionTitle;
    private readonly string _summaryCopy;
    private readonly Label _titleLabel = new();
    private readonly Label _sectionLabel = new();
    private readonly Panel _hairlineRule = new();
    private readonly Panel _cardPanel = new();
    private readonly Label _cardHeading = new();
    private readonly Label _cardCopy = new();
    private readonly StatusPillLabel _presetPill = new() { Variant = StatusBadgeVariant.Neutral, Visible = false, Width = 240 };

    private CodeAnastasyaPalette _palette = CodeAnastasyaPalette.CreateLight();
    private TypographyRegistry? _typography;

    public Phase3PlaceholderView(string viewTitle, string sectionTitle, string summaryCopy)
    {
        _viewTitle = viewTitle;
        _sectionTitle = sectionTitle;
        _summaryCopy = summaryCopy;

        DoubleBuffered = true;
        AutoScroll = true;
        Dock = DockStyle.Fill;
        Padding = new Padding(24, 20, 24, 24);

        _titleLabel.Dock = DockStyle.Top;
        _titleLabel.Height = 52;
        _titleLabel.TextAlign = ContentAlignment.BottomLeft;

        _sectionLabel.Dock = DockStyle.Top;
        _sectionLabel.Height = 28;
        _sectionLabel.TextAlign = ContentAlignment.BottomLeft;

        _hairlineRule.Dock = DockStyle.Top;
        _hairlineRule.Height = 1;

        var spacer = new Panel { Dock = DockStyle.Top, Height = 20 };

        _cardPanel.Dock = DockStyle.Top;
        _cardPanel.Height = 172;
        _cardPanel.Padding = new Padding(20);
        _cardPanel.Paint += (_, e) =>
        {
            RoundedDrawing.FillAndDrawRounded(
                e.Graphics,
                _cardPanel.ClientRectangle,
                radius: 12,
                fill: _palette.Gray50,
                border: _palette.Gray200,
                borderWidth: 1f);
        };

        _presetPill.Location = new Point(20, 20);
        _cardHeading.Location = new Point(20, 52);
        _cardHeading.AutoSize = true;
        _cardHeading.Text = "Scheduled for Phase 3";

        _cardCopy.Location = new Point(20, 84);
        _cardCopy.MaximumSize = new Size(580, 0);
        _cardCopy.AutoSize = true;
        _cardCopy.Text = _summaryCopy;

        _cardPanel.Controls.Add(_presetPill);
        _cardPanel.Controls.Add(_cardHeading);
        _cardPanel.Controls.Add(_cardCopy);

        Controls.Add(_cardPanel);
        Controls.Add(spacer);
        Controls.Add(_hairlineRule);
        Controls.Add(_sectionLabel);
        Controls.Add(_titleLabel);
    }

    public string? ActivePreset { get; private set; }

    public bool HasUnsavedChanges => false;

    public void SetPresetFilter(string? preset)
    {
        ActivePreset = string.IsNullOrWhiteSpace(preset) ? null : preset.Trim();
        _presetPill.Visible = ActivePreset is not null;
        _presetPill.Text = ActivePreset is null ? string.Empty : $"FILTER PRESET: {ActivePreset.ToUpperInvariant()}";
        _cardHeading.Location = new Point(20, _presetPill.Visible ? 54 : 24);
        _cardCopy.Location = new Point(20, _presetPill.Visible ? 84 : 56);
    }

    public void ApplyTheme(CodeAnastasyaPalette palette, TypographyRegistry typography)
    {
        _palette = palette;
        _typography = typography;
        BackColor = palette.Background;

        _titleLabel.Font = typography.PageTitle;
        _titleLabel.ForeColor = palette.Ink;
        _titleLabel.BackColor = palette.Background;
        _titleLabel.Text = typography.FormatDisplayText(_viewTitle);

        _sectionLabel.Font = typography.SectionHeader;
        _sectionLabel.ForeColor = palette.TextMuted;
        _sectionLabel.BackColor = palette.Background;
        _sectionLabel.Text = typography.FormatDisplayText(_sectionTitle);

        _hairlineRule.BackColor = palette.Gray200;
        _cardPanel.BackColor = palette.Background;
        _cardHeading.Font = typography.Heading3;
        _cardHeading.ForeColor = palette.Ink;
        _cardHeading.BackColor = palette.Gray50;
        _cardCopy.Font = typography.BodyUI;
        _cardCopy.ForeColor = palette.Gray500;
        _cardCopy.BackColor = palette.Gray50;

        _presetPill.ApplyTheme(palette, typography, reducedMotion: true);
        _cardPanel.Invalidate();
    }

    public bool TrySaveChanges() => true;

    public void DiscardChanges()
    {
    }
}
