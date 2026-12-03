using System.Drawing;
using System.Windows.Forms;

namespace StudioBench.Forms;

public sealed class MainShellForm : Form
{
    public MainShellForm()
    {
        Text = "StudioBench";
        StartPosition = FormStartPosition.CenterScreen;
        MinimumSize = new Size(800, 440);
        AutoScroll = true;
        ClientSize = new Size(1280, 720);

        var placeholderLabel = new Label
        {
            Text = "StudioBench — Phase 2 Slice A (Solution Scaffold)",
            AutoSize = true,
            Location = new Point(24, 24)
        };

        Controls.Add(placeholderLabel);
        ClampBoundsToWorkingArea();
    }

    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        ClampBoundsToWorkingArea();
    }

    private void ClampBoundsToWorkingArea()
    {
        var workingArea = Screen.FromControl(this).WorkingArea;
        if (workingArea.Width <= 0 || workingArea.Height <= 0)
        {
            return;
        }

        var minWidth = Math.Min(MinimumSize.Width, workingArea.Width);
        var minHeight = Math.Min(MinimumSize.Height, workingArea.Height);
        if (minWidth != MinimumSize.Width || minHeight != MinimumSize.Height)
        {
            MinimumSize = new Size(minWidth, minHeight);
        }

        var clampedWidth = Math.Clamp(Width, minWidth, workingArea.Width);
        var clampedHeight = Math.Clamp(Height, minHeight, workingArea.Height);
        var maxX = workingArea.Right - clampedWidth;
        var maxY = workingArea.Bottom - clampedHeight;
        var clampedX = Math.Clamp(Left, workingArea.Left, Math.Max(workingArea.Left, maxX));
        var clampedY = Math.Clamp(Top, workingArea.Top, Math.Max(workingArea.Top, maxY));

        Bounds = new Rectangle(clampedX, clampedY, clampedWidth, clampedHeight);
    }
}
