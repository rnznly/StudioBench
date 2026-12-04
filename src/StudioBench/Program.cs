using System;
using System.Threading;
using System.Windows.Forms;
using StudioBench.Contracts;
using StudioBench.Data;
using StudioBench.Data.Repositories;
using StudioBench.Services;

namespace StudioBench;

internal static class Program
{
    private const string GenericFatalErrorMessage =
        "StudioBench encountered an unexpected error. Please restart the application.";

    private static IAppLogger? _logger;

    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
        Application.ThreadException += OnThreadException;
        AppDomain.CurrentDomain.UnhandledException += OnUnhandledException;

        QuestPDF.Settings.License = QuestPDF.Infrastructure.LicenseType.Community;

        var dateProvider = new SystemDateProvider();
        var logger = new AppLogger(dateProvider: dateProvider);
        _logger = logger;

        var eventBus = new InMemoryEventBus(logger);
        var connectionFactory = new SqliteConnectionFactory();
        var databaseInitializer = new DatabaseInitializer(connectionFactory, eventBus, dateProvider, logger);

        var initResult = databaseInitializer.Initialize();
        if (!initResult.IsSuccess)
        {
            logger.LogError(initResult.Error?.Message ?? "Database initialization failed.");
            ShowStartupErrorDialog(initResult.Error?.Message ?? "Unable to initialize local workspace database.");
            return;
        }

        var studioProfileRepo = new StudioProfileRepository(connectionFactory);
        var clientRepo = new ClientRepository(connectionFactory, dateProvider);
        var dashboardRepo = new DashboardRepository(connectionFactory, dateProvider);

        IStudioService studioService = new StudioService(studioProfileRepo, connectionFactory, eventBus, dateProvider, logger);
        IClientService clientService = new ClientService(clientRepo, eventBus, dateProvider, logger);
        IDashboardService dashboardService = new DashboardService(dashboardRepo, logger);

        // Phase 3 hook: run IInvoiceService.RefreshOverdueStatuses() immediately after startup initialization succeeds.
        _ = studioService;
        _ = clientService;
        _ = dashboardService;

        Application.Run(new Forms.MainShellForm());
    }

    private static void OnThreadException(object sender, ThreadExceptionEventArgs e)
    {
        _logger?.LogError("Unhandled UI thread exception.", e.Exception);
        ShowFatalErrorDialog();
    }

    private static void OnUnhandledException(object sender, UnhandledExceptionEventArgs e)
    {
        var ex = e.ExceptionObject as Exception;
        _logger?.LogError("Unhandled AppDomain exception.", ex);
        ShowFatalErrorDialog();
    }

    private static void ShowStartupErrorDialog(string message)
    {
        MessageBox.Show(
            message,
            "StudioBench",
            MessageBoxButtons.OK,
            MessageBoxIcon.Error);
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
