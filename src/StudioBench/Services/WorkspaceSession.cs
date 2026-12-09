using Microsoft.Data.Sqlite;
using StudioBench.Contracts;
using StudioBench.Data;
using StudioBench.Models;

namespace StudioBench.Services;

/// <summary>
/// Coordinates switching the active WinForms workspace between live <c>studio.db</c>
/// and isolated <c>demo.db</c> while preserving live database integrity.
/// </summary>
public sealed class WorkspaceSession
{
    private readonly IDateProvider _dateProvider;
    private readonly IAppLogger? _logger;
    private readonly string? _schemaSqlPath;

    public WorkspaceSession(
        SqliteConnectionFactory liveConnectionFactory,
        SqliteConnectionFactory demoConnectionFactory,
        IDateProvider? dateProvider = null,
        IAppLogger? logger = null,
        string? schemaSqlPath = null)
    {
        LiveConnectionFactory = liveConnectionFactory ??
            throw new ArgumentNullException(nameof(liveConnectionFactory));
        DemoConnectionFactory = demoConnectionFactory ??
            throw new ArgumentNullException(nameof(demoConnectionFactory));
        _dateProvider = dateProvider ?? new SystemDateProvider();
        _logger = logger;
        _schemaSqlPath = schemaSqlPath;
        ActiveConnectionFactory = new SqliteConnectionFactory(() =>
            IsDemoMode ? DemoConnectionFactory.DatabasePath : LiveConnectionFactory.DatabasePath);
    }

    public event EventHandler? ModeChanged;

    public SqliteConnectionFactory LiveConnectionFactory { get; }

    public SqliteConnectionFactory DemoConnectionFactory { get; }

    public SqliteConnectionFactory ActiveConnectionFactory { get; }

    public bool IsDemoMode { get; private set; }

    public string ActiveDatabasePath => ActiveConnectionFactory.DatabasePath;

    public ServiceResult<bool> EnterDemoMode()
    {
        if (LiveConnectionFactory.ConflictsWithLiveDatabasePath(DemoConnectionFactory.DatabasePath) ||
            DemoConnectionFactory.ConflictsWithLiveDatabasePath(LiveConnectionFactory.DatabasePath))
        {
            return ServiceResult<bool>.Fail(
                ErrorCodes.StorageIo,
                "Demo database path conflicts with the live studio database.");
        }

        var init = new DatabaseInitializer(
            DemoConnectionFactory,
            NullEventBus.Instance,
            _dateProvider,
            _logger,
            _schemaSqlPath).Initialize();
        if (!init.IsSuccess)
        {
            return ServiceResult<bool>.Fail(init.Error!);
        }

        SqliteConnection.ClearAllPools();
        if (!IsDemoMode)
        {
            IsDemoMode = true;
            ModeChanged?.Invoke(this, EventArgs.Empty);
        }

        return ServiceResult<bool>.Ok(true);
    }

    public ServiceResult<bool> ExitDemoMode()
    {
        SqliteConnection.ClearAllPools();
        if (IsDemoMode)
        {
            IsDemoMode = false;
            ModeChanged?.Invoke(this, EventArgs.Empty);
        }

        return ServiceResult<bool>.Ok(true);
    }

    internal sealed class NullEventBus : IEventBus
    {
        public static readonly NullEventBus Instance = new();

        public void Publish(DomainEventEnvelope domainEvent)
        {
        }

        public IDisposable Subscribe(string eventType, Action<DomainEventEnvelope> handler) =>
            NoopDisposable.Instance;

        public IDisposable SubscribeAll(Action<DomainEventEnvelope> handler) =>
            NoopDisposable.Instance;

        private sealed class NoopDisposable : IDisposable
        {
            public static readonly NoopDisposable Instance = new();

            public void Dispose()
            {
            }
        }
    }
}
