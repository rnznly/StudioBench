using System.Drawing;
using System.Windows.Forms;

namespace StudioBench.Forms;

public sealed class MainShellForm : Form
{
    public MainShellForm()
    {
        Text = "StudioBench";
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size(1280, 720);

        var placeholderLabel = new Label
        {
            Text = "StudioBench — Phase 2 Slice A (Solution Scaffold)",
            AutoSize = true,
            Location = new Point(24, 24)
        };

        Controls.Add(placeholderLabel);
    }
}
