using Microsoft.Data.Sqlite;
using StudioBench.Contracts;
using StudioBench.Data;
using StudioBench.Data.Repositories;
using StudioBench.Models;
using StudioBench.Services;

namespace StudioBench.Tests;

internal sealed class FakeDateProvider : IDateProvider
{
    public FakeDateProvider(DateOnly? today = null, DateTimeOffset? utcNow = null)
    {
        Today = today ?? new DateOnly(2026, 6, 15);
        UtcNow = utcNow ?? new DateTimeOffset(2026, 6, 15, 8, 30, 0, TimeSpan.Zero);
    }

    public DateOnly Today { get; set; }

    public DateTimeOffset UtcNow { get; set; }
}

internal sealed class TestWorkspace : IDisposable
{
    public string RootDirectory { get; }
    public string DatabasePath { get; }
    public string LogPath { get; }
    public FakeDateProvider DateProvider { get; }
    public AppLogger Logger { get; }
    public InMemoryEventBus EventBus { get; }
    public SqliteConnectionFactory ConnectionFactory { get; }
    public DatabaseInitializer DatabaseInitializer { get; }
    public List<DomainEventEnvelope> PublishedEvents { get; } = [];

    private readonly IDisposable _subscription;

    public TestWorkspace(DateOnly? today = null, DateTimeOffset? utcNow = null)
    {
        RootDirectory = Path.Combine(Path.GetTempPath(), $"studiobench-p2b-{Guid.NewGuid():N}");
        Directory.CreateDirectory(RootDirectory);

        DatabasePath = Path.Combine(RootDirectory, "studio.db");
        LogPath = Path.Combine(RootDirectory, "app.log");
        DateProvider = new FakeDateProvider(today, utcNow);
        Logger = new AppLogger(LogPath, DateProvider);
        EventBus = new InMemoryEventBus(Logger);
        _subscription = EventBus.SubscribeAll(domainEvent =>
        {
            lock (PublishedEvents)
            {
                PublishedEvents.Add(domainEvent);
            }
        });

        ConnectionFactory = new SqliteConnectionFactory(DatabasePath);
        DatabaseInitializer = new DatabaseInitializer(ConnectionFactory, EventBus, DateProvider, Logger);
    }

    public StudioService CreateStudioService() =>
        new(new StudioProfileRepository(ConnectionFactory), ConnectionFactory, EventBus, DateProvider, Logger);

    public ClientService CreateClientService() =>
        new(new ClientRepository(ConnectionFactory, DateProvider), EventBus, DateProvider, Logger);

    public DashboardService CreateDashboardService() =>
        new(new DashboardRepository(ConnectionFactory, DateProvider), Logger);

    public ProjectService CreateProjectService() =>
        new(
            new ProjectRepository(ConnectionFactory, DateProvider),
            new DeliverableRepository(ConnectionFactory),
            EventBus,
            DateProvider,
            Logger);

    public InvoiceService CreateInvoiceService() =>
        new(
            new InvoiceRepository(ConnectionFactory, DateProvider),
            new PaymentRepository(ConnectionFactory),
            EventBus,
            DateProvider,
            Logger);

    public PdfExportService CreatePdfExportService() =>
        new(
            new InvoiceRepository(ConnectionFactory, DateProvider),
            EventBus,
            DateProvider,
            Logger);

    public DatabaseHealthService CreateDatabaseHealthService() =>
        new(ConnectionFactory, Logger, eventBus: EventBus);

    public void Dispose()
    {
        _subscription.Dispose();
        SqliteConnection.ClearAllPools();

        if (Directory.Exists(RootDirectory))
        {
            Directory.Delete(RootDirectory, recursive: true);
        }
    }
}
