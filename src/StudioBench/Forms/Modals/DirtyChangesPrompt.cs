using System.Drawing;
using System.Windows.Forms;
using StudioBench.UI;

namespace StudioBench.Forms.Modals;

/// <summary>
/// Shared sizing and non-activating translucent backdrop helpers for <c>CodeAnastasyaMinimal.md</c> §4.1 / §6.3.C modals.
/// </summary>
public static class ModalDialogHelper
{
    public static void ClampModalToWorkingArea(Form modal, Control? owner, int targetWidth, int targetHeight)
    {
        ArgumentNullException.ThrowIfNull(modal);

        var screen = owner is not null && !owner.IsDisposed
            ? Screen.FromControl(owner)
            : Screen.FromControl(modal);
        var workingArea = screen.WorkingArea;
        if (workingArea.Width <= 0 || workingArea.Height <= 0)
        {
            return;
        }

        var maxWidth = Math.Max(300, workingArea.Width - 64);
        var maxHeight = Math.Max(260, workingArea.Height - 64);
        var width = Math.Clamp(targetWidth, Math.Min(320, maxWidth), maxWidth);
        var height = Math.Clamp(targetHeight, Math.Min(240, maxHeight), maxHeight);

        modal.MinimumSize = new Size(Math.Min(320, maxWidth), Math.Min(220, maxHeight));
        modal.MaximumSize = new Size(maxWidth, maxHeight);
        modal.Size = new Size(width, height);

        if (owner is Form ownerForm && ownerForm.Visible && ownerForm.WindowState != FormWindowState.Minimized)
        {
            var centerX = ownerForm.Left + ((ownerForm.Width - width) / 2);
            var centerY = ownerForm.Top + ((ownerForm.Height - height) / 2);
            modal.Location = new Point(
                Math.Clamp(centerX, workingArea.Left, Math.Max(workingArea.Left, workingArea.Right - width)),
                Math.Clamp(centerY, workingArea.Top, Math.Max(workingArea.Top, workingArea.Bottom - height)));
        }
        else
        {
            modal.Location = new Point(
                workingArea.Left + Math.Max(0, (workingArea.Width - width) / 2),
                workingArea.Top + Math.Max(0, (workingArea.Height - height) / 2));
        }
    }

    public static DialogResult ShowWithBackdrop(Form modal, Form? owner)
    {
        ArgumentNullException.ThrowIfNull(modal);

        if (owner is null || !owner.Visible || owner.WindowState == FormWindowState.Minimized)
        {
            return modal.ShowDialog();
        }

        // Enabled MUST remain true on owned Forms in WinForms; ShowWithoutActivation avoids stealing focus.
        using var backdrop = new BackdropOverlayForm(
            owner.Bounds,
            owner.BackColor.GetBrightness() < 0.5f ? Color.FromArgb(244, 244, 245) : Color.FromArgb(10, 10, 10));

        backdrop.Show(owner);
        try
        {
            return modal.ShowDialog(owner);
        }
        finally
        {
            if (!backdrop.IsDisposed)
            {
                backdrop.Close();
            }
        }
    }

    private sealed class BackdropOverlayForm : Form
    {
        public BackdropOverlayForm(Rectangle bounds, Color tint)
        {
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.Manual;
            Bounds = bounds;
            BackColor = tint;
            Opacity = 0.30;
            ShowInTaskbar = false;
            ControlBox = false;
            TabStop = false;
        }

        protected override bool ShowWithoutActivation => true;
    }
}

/// <summary>
/// Compact monochrome unsaved-changes confirmation modal (<c>Save / Discard / Cancel</c>).
/// </summary>
public sealed class DirtyChangesPrompt : Form
{
    private readonly CodeAnastasyaPalette _palette;
    private readonly TypographyRegistry _typography;

    public DirtyChangesPrompt(
        CodeAnastasyaPalette palette,
        TypographyRegistry typography,
        string promptTitle = "unsaved changes",
        string promptBody = "You have unsaved edits. Save your changes before leaving?")
    {
        _palette = palette;
        _typography = typography;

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
            Text = typography.FormatDisplayText(promptTitle),
            Font = typography.Heading2,
            ForeColor = palette.Ink,
            BackColor = palette.Background,
            Dock = DockStyle.Top,
            Height = 32,
            TextAlign = ContentAlignment.MiddleLeft
        };

        var bodyLabel = new Label
        {
            Text = promptBody,
            Font = typography.BodyUI,
            ForeColor = palette.Gray500,
            BackColor = palette.Background,
            Dock = DockStyle.Top,
            AutoSize = true,
            MaximumSize = new Size(344, 0),
            Padding = new Padding(0, 6, 0, 16)
        };

        var btnCancel = new MonochromeButton
        {
            Text = "cancel",
            Kind = MonochromeButtonKind.Secondary,
            Size = new Size(88, 34),
            DialogResult = DialogResult.Cancel
        };
        btnCancel.ApplyTheme(palette, typography);
        btnCancel.Click += (_, _) =>
        {
            DialogResult = DialogResult.Cancel;
            Close();
        };

        var btnDiscard = new MonochromeButton
        {
            Text = "discard",
            Kind = MonochromeButtonKind.Secondary,
            Size = new Size(92, 34),
            DialogResult = DialogResult.No
        };
        btnDiscard.ApplyTheme(palette, typography);
        btnDiscard.Click += (_, _) =>
        {
            DialogResult = DialogResult.No;
            Close();
        };

        var btnSave = new MonochromeButton
        {
            Text = "save changes",
            Kind = MonochromeButtonKind.Primary,
            Size = new Size(124, 34),
            DialogResult = DialogResult.Yes
        };
        btnSave.ApplyTheme(palette, typography);
        btnSave.Click += (_, _) =>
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
        footer.Controls.Add(btnSave);
        footer.Controls.Add(btnDiscard);
        footer.Controls.Add(btnCancel);

        Controls.Add(footer);
        Controls.Add(bodyLabel);
        Controls.Add(titleLabel);

        AcceptButton = btnSave;
        CancelButton = btnCancel;
        ModalDialogHelper.ClampModalToWorkingArea(this, null, 412, 206);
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

    public static DialogResult ShowPrompt(Form? owner, CodeAnastasyaPalette palette, TypographyRegistry typography)
    {
        using var prompt = new DirtyChangesPrompt(palette, typography);
        ModalDialogHelper.ClampModalToWorkingArea(prompt, owner, 412, 206);
        return ModalDialogHelper.ShowWithBackdrop(prompt, owner);
    }
}
