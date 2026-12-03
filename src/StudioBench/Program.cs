using System;
using System.Threading;
using System.Windows.Forms;

namespace StudioBench;

internal static class Program
{
    private const string GenericFatalErrorMessage =
        "StudioBench encountered an unexpected error. Please restart the application.";

    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
        Application.ThreadException += OnThreadException;
        AppDomain.CurrentDomain.UnhandledException += OnUnhandledException;

        QuestPDF.Settings.License = QuestPDF.Infrastructure.LicenseType.Community;
        Application.Run(new Forms.MainShellForm());
    }

    private static void OnThreadException(object sender, ThreadExceptionEventArgs e)
    {
        // TODO (P2B): Log e.Exception via IAppLogger.LogError(...) to %LocalAppData%\StudioBench\app.log.
        _ = e.Exception;
        ShowFatalErrorDialog();
    }

    private static void OnUnhandledException(object sender, UnhandledExceptionEventArgs e)
    {
        // TODO (P2B): Log e.ExceptionObject as Exception via IAppLogger.LogError(...) to %LocalAppData%\StudioBench\app.log.
        _ = e.ExceptionObject;
        ShowFatalErrorDialog();
    }

    private static void ShowFatalErrorDialog()
    {
        MessageBox.Show(
            GenericFatalErrorMessage,
            "StudioBench",
            MessageBoxButtons.OK,
            MessageBoxIcon.Error);
    }
}
