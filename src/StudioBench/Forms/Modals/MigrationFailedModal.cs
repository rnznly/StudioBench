using System.Drawing;
using System.Windows.Forms;
using StudioBench.UI;

namespace StudioBench.Forms.Modals;

/// <summary>
/// Monochrome alert modal displayed on <c>system.migration.failed</c> with rollback details
/// and an action to export a sanitized diagnostics bundle per <c>events_stage_4.md</c>.
/// </summary>
public sealed class MigrationFailedModal : Form
{
    private readonly CodeAnastasyaPalette _palette;

    public MigrationFailedModal(
        CodeAnastasyaPalette palette,
        TypographyRegistry typography,
        string migrationName,
        int preservedVersion,
        string backupPath,
        bool rolledBack,
        string errorMessage,
        bool canExportDiagnostics)
    {
        ArgumentNullException.ThrowIfNull(palette);
        ArgumentNullException.ThrowIfNull(typography);
        _palette = palette;

        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.Manual;
        ShowInTaskbar = false;
        AutoScroll = true;
        Padding = new Padding(28, 24, 28, 24);
        BackColor = palette.Background;
        KeyPreview = true;
        DoubleBuffered = true;

        var titleLabel = new Label
        {
            Text = typography.FormatDisplayText("! migration failed"),
            Font = typography.Heading2,
            ForeColor = palette.Ink,
            BackColor = palette.Background,
            Dock = DockStyle.Top,
            Height = 32,
            TextAlign = ContentAlignment.MiddleLeft
        };

        var safeName = string.IsNullOrWhiteSpace(migrationName) ? "unknown migration" : migrationName.Trim();
        var safeBackup = string.IsNullOrWhiteSpace(backupPath) ? "pre-migration backup unavailable" : backupPath.Trim();
        var safeError = string.IsNullOrWhiteSpace(errorMessage) ? "Migration step failed cleanly." : errorMessage.Trim();
        var rollbackLine = rolledBack
            ? $"Database transaction rolled back cleanly (preserved schema v{preservedVersion})."
            : $"Migration aborted near schema v{preservedVersion}; verify database integrity.";

        var bodyLabel = new Label
        {
            Text =
                $"Migration '{safeName}' could not be applied.\n\n" +
                $"{rollbackLine}\n" +
                $"Pre-migration backup retained at:\n{safeBackup}\n\n" +
                $"Details: {safeError}",
            Font = typography.BodyUI,
            ForeColor = palette.Gray500,
            BackColor = palette.Background,
            Dock = DockStyle.Top,
            AutoSize = true,
            MaximumSize = new Size(416, 0),
            Padding = new Padding(0, 6, 0, 16)
        };

        var btnClose = new MonochromeButton
        {
            Text = "close",
            Kind = MonochromeButtonKind.Secondary,
            Size = new Size(92, 34),
            DialogResult = DialogResult.Cancel
        };
        btnClose.ApplyTheme(palette, typography);
        btnClose.Click += (_, _) =>
        {
            DialogResult = DialogResult.Cancel;
            Close();
        };

        var btnExport = new MonochromeButton
        {
            Text = "export diagnostics ↗",
            Kind = MonochromeButtonKind.Primary,
            Size = new Size(176, 34),
            Enabled = canExportDiagnostics,
            DialogResult = DialogResult.Yes
        };
        btnExport.ApplyTheme(palette, typography);
        btnExport.Click += (_, _) =>
        {
            DialogResult = DialogResult.Yes;
            Close();
        };

        var footer = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            FlowDirection = FlowDirection.RightToLeft,
            WrapContents = true,
            AutoSize = true,
            BackColor = palette.Background
        };
        footer.Controls.Add(btnExport);
        footer.Controls.Add(btnClose);

        Controls.Add(footer);
        Controls.Add(bodyLabel);
        Controls.Add(titleLabel);

        AcceptButton = canExportDiagnostics ? btnExport : btnClose;
        CancelButton = btnClose;
        ModalDialogHelper.ClampModalToWorkingArea(this, null, 480, 276);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        RoundedDrawing.FillAndDrawRounded(
            e.Graphics,
            ClientRectangle,
            radius: 16,
            fill: _palette.Background,
            border: _palette.ControlBorder,
            borderWidth: 1f);
    }

    public static DialogResult ShowModal(
        Form? owner,
        CodeAnastasyaPalette palette,
        TypographyRegistry typography,
        string migrationName,
        int preservedVersion,
        string backupPath,
        bool rolledBack,
        string errorMessage,
        bool canExportDiagnostics)
    {
        using var modal = new MigrationFailedModal(
            palette,
            typography,
            migrationName,
            preservedVersion,
            backupPath,
            rolledBack,
            errorMessage,
            canExportDiagnostics);
        ModalDialogHelper.ClampModalToWorkingArea(modal, owner, 480, 276);
        return ModalDialogHelper.ShowWithBackdrop(modal, owner);
    }
}
