using System;
using System.Threading;
using System.Windows.Forms;
using StudioBench.Contracts;
using StudioBench.Data;
using StudioBench.Data.Repositories;
using StudioBench.Services;
using StudioBench.Services.Pdf;
using StudioBench.UI;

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

        var dateProvider = new SystemDateProvider();
        var logger = new AppLogger(dateProvider: dateProvider);
        _logger = logger;

        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
        Application.ThreadException += OnThreadException;
        AppDomain.CurrentDomain.UnhandledException += OnUnhandledException;

        QuestPDF.Settings.License = QuestPDF.Infrastructure.LicenseType.Community;
        PdfFontRegistration.EnsureRegistered(logger: logger);

        var eventBus = new InMemoryEventBus(logger);
        logger.AttachEventBus(eventBus);
        var liveConnectionFactory = new SqliteConnectionFactory();
        var databaseInitializer = new DatabaseInitializer(liveConnectionFactory, eventBus, dateProvider, logger);

        var initResult = databaseInitializer.Initialize();
        if (!initResult.IsSuccess)
        {
            logger.LogError(initResult.Error?.Message ?? "Database initialization failed.");
            ShowStartupErrorDialog(initResult.Error?.Message ?? "Unable to initialize local workspace database.");
            return;
        }

        var demoConnectionFactory = new SqliteConnectionFactory(SqliteConnectionFactory.GetDefaultDemoDatabasePath());
        var workspaceSession = new WorkspaceSession(liveConnectionFactory, demoConnectionFactory, dateProvider, logger);
        var activeConnectionFactory = workspaceSession.ActiveConnectionFactory;

        IAppBootstrapService bootstrapService = new AppBootstrapService(
            eventBus: eventBus,
            isP2BBackendWired: true);

        var studioProfileRepo = new StudioProfileRepository(activeConnectionFactory);
        var clientRepo = new ClientRepository(activeConnectionFactory, dateProvider);
        var projectRepo = new ProjectRepository(activeConnectionFactory, dateProvider);
        var deliverableRepo = new DeliverableRepository(activeConnectionFactory);
        var invoiceRepo = new InvoiceRepository(activeConnectionFactory, dateProvider);
        var paymentRepo = new PaymentRepository(activeConnectionFactory);
        var dashboardRepo = new DashboardRepository(activeConnectionFactory, dateProvider);

        IStudioService studioService = new StudioService(studioProfileRepo, activeConnectionFactory, eventBus, dateProvider, logger);
        IClientService clientService = new ClientService(clientRepo, eventBus, dateProvider, logger);
        IProjectService projectService = new ProjectService(projectRepo, deliverableRepo, eventBus, dateProvider, logger);
        IInvoiceService invoiceService = new InvoiceService(invoiceRepo, paymentRepo, eventBus, dateProvider, logger);
        IPdfExportService pdfExportService = new PdfExportService(invoiceRepo, eventBus, dateProvider, logger);
        IDashboardService dashboardService = new DashboardService(dashboardRepo, logger);
        IDatabaseHealthService databaseHealthService = new DatabaseHealthService(
            activeConnectionFactory,
            logger,
            eventBus: eventBus);
        IReportExportService reportExportService = new ReportExportService(
            invoiceService,
            clientService,
            projectService,
            eventBus,
            dateProvider,
            logger);
        IAppDiagnosticsService appDiagnosticsService = new AppDiagnosticsService(
            databaseHealthService,
            eventBus,
            dateProvider,
            logger);
        IMigrationService migrationService = new MigrationService(
            liveConnectionFactory,
            eventBus,
            dateProvider,
            logger);
        IDemoSeedService demoSeedService = new DemoSeedService(
            demoConnectionFactory,
            liveConnectionFactory,
            eventBus,
            dateProvider,
            logger);
        IReleaseManifestService releaseManifestService = new ReleaseManifestService(logger: logger);

        var overdueSync = invoiceService.RefreshOverdueStatuses();
        if (!overdueSync.IsSuccess)
        {
            logger.LogWarning($"Startup overdue refresh skipped: {overdueSync.Error?.Message}");
        }

        using var themeManager = new ThemeManager(logger: logger);
        using var mainShell = new Forms.MainShellForm(
            studioService,
            clientService,
            dashboardService,
            bootstrapService,
            eventBus,
            logger,
            themeManager,
            projectService: projectService,
            invoiceService: invoiceService,
            pdfExportService: pdfExportService,
            dateProvider: dateProvider,
            reportExportService: reportExportService,
            appDiagnosticsService: appDiagnosticsService,
            databaseHealthService: databaseHealthService,
            migrationService: migrationService,
            demoSeedService: demoSeedService,
            releaseManifestService: releaseManifestService,
            workspaceSession: workspaceSession);

        Application.Run(mainShell);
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
