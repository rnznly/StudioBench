using System;
using System.Windows.Forms;

namespace StudioBench;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();
        QuestPDF.Settings.License = QuestPDF.Infrastructure.LicenseType.Community;
        Application.Run(new Forms.MainShellForm());
    }
}
