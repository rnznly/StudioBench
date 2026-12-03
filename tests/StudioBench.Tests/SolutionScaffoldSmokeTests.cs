using System.Reflection;
using StudioBench.Contracts;
using StudioBench.Models;
using StudioBench.Services;
using Xunit;

namespace StudioBench.Tests;

public sealed class SolutionScaffoldSmokeTests
{
    [Fact]
    public void FrozenCodeCatalogs_MatchExactStage1CountsAndValues()
    {
        Assert.Equal(8, ErrorCodes.All.Count);
        Assert.Contains("ERR_VALIDATION_FAILED", ErrorCodes.All);
        Assert.Contains("ERR_NOT_FOUND", ErrorCodes.All);
        Assert.Contains("ERR_DUPLICATE_INVOICE_NO", ErrorCodes.All);
        Assert.Contains("ERR_ENTITY_IN_USE", ErrorCodes.All);
        Assert.Contains("ERR_INVOICE_EMPTY", ErrorCodes.All);
        Assert.Contains("ERR_OVERPAYMENT_NOT_ALLOWED", ErrorCodes.All);
        Assert.Contains("ERR_INVALID_STATE_TRANSITION", ErrorCodes.All);
        Assert.Contains("ERR_STORAGE_IO", ErrorCodes.All);

        Assert.Equal(9, ValidationRuleCodes.All.Count);
        Assert.Contains("REQUIRED", ValidationRuleCodes.All);
        Assert.Contains("MIN_LENGTH", ValidationRuleCodes.All);
        Assert.Contains("MAX_LENGTH", ValidationRuleCodes.All);
        Assert.Contains("RANGE", ValidationRuleCodes.All);
        Assert.Contains("PATTERN", ValidationRuleCodes.All);
        Assert.Contains("DATE_ORDER", ValidationRuleCodes.All);
        Assert.Contains("MIN_ITEMS", ValidationRuleCodes.All);
        Assert.Contains("REQUIRED_TABLES", ValidationRuleCodes.All);
        Assert.Contains("EMPTY_DATASET", ValidationRuleCodes.All);

        Assert.Equal(17, DomainEventTypes.All.Count);
        Assert.Equal(6, DomainEventSources.All.Count);
        Assert.Equal(
            ["DatabaseInitializer", "StudioService", "ClientService", "ProjectService", "InvoiceService", "PdfExportService"],
            DomainEventSources.All);
    }

    [Fact]
    public void DomainModels_UseExpectedDefaults()
    {
        var envelope = new DomainEventEnvelope();
        Assert.Equal("1.0", envelope.SchemaVersion);

        var profile = new StudioProfile();
        Assert.Equal(1, profile.Id);
        Assert.Equal("₱", profile.CurrencySymbol);

        var projectRequest = new CreateProjectRequest();
        Assert.Equal(ProjectStatus.Lead, projectRequest.Status);
        Assert.Equal(3, projectRequest.MaxRevisions);
    }

    [Theory]
    [InlineData(typeof(CreateProjectRequest), nameof(CreateProjectRequest.AgreedRate))]
    [InlineData(typeof(Project), nameof(Project.AgreedRate))]
    [InlineData(typeof(InvoiceItemInput), nameof(InvoiceItemInput.UnitPrice))]
    [InlineData(typeof(InvoiceItem), nameof(InvoiceItem.UnitPrice))]
    [InlineData(typeof(InvoiceItem), nameof(InvoiceItem.LineTotal))]
    [InlineData(typeof(Invoice), nameof(Invoice.TotalAmount))]
    [InlineData(typeof(Invoice), nameof(Invoice.AmountPaid))]
    [InlineData(typeof(Invoice), nameof(Invoice.RemainingBalance))]
    [InlineData(typeof(RecordPaymentRequest), nameof(RecordPaymentRequest.AmountPaid))]
    [InlineData(typeof(Payment), nameof(Payment.AmountPaid))]
    [InlineData(typeof(DashboardSummary), nameof(DashboardSummary.TotalUnpaidAmount))]
    public void MonetaryProperties_UseDecimalType(Type modelType, string propertyName)
    {
        var property = modelType.GetProperty(propertyName, BindingFlags.Public | BindingFlags.Instance);
        Assert.NotNull(property);
        Assert.Equal(typeof(decimal), property!.PropertyType);
    }

    [Fact]
    public void SchemaSqlPlaceholder_IsCopiedToOutputWithoutDdl()
    {
        var schemaSqlPath = Path.Combine(AppContext.BaseDirectory, "Data", "schema.sql");
        Assert.True(File.Exists(schemaSqlPath), $"Expected copied placeholder at {schemaSqlPath}");

        var content = File.ReadAllText(schemaSqlPath);
        Assert.DoesNotContain("CREATE TABLE", content, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void AppBootstrapService_GetRuntimeInfo_ReturnsDefaultLocalAppDataPaths()
    {
        var service = new AppBootstrapService();
        var result = service.GetRuntimeInfo();

        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Data);

        var expectedDataDir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "StudioBench");

        Assert.Equal("StudioBench", result.Data!.AppName);
        Assert.Equal("1.0.2-stage1", result.Data.ContractVersion);
        Assert.Equal("net8.0-windows", result.Data.TargetFramework);
        Assert.False(result.Data.IsP2BBackendWired);
        Assert.Equal(Path.Combine(expectedDataDir, "studio.db"), result.Data.DatabasePath);
        Assert.Equal(Path.Combine(expectedDataDir, "app.log"), result.Data.LogPath);
        Assert.Equal(Path.Combine(expectedDataDir, "ui-prefs.json"), result.Data.UiPrefsPath);
    }

    [Fact]
    public void AppBootstrapService_VerifyScaffold_PassesInIsolatedTempDirectory()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), $"studiobench-p2a-{Guid.NewGuid():N}");
        try
        {
            var service = new AppBootstrapService(localDataDirectory: tempDir);
            var result = service.VerifyScaffold();

            Assert.True(result.IsSuccess);
            Assert.NotNull(result.Data);
            Assert.True(result.Data!.Passed);
            Assert.True(result.Data.DataDirectoryReady);
            Assert.True(result.Data.SchemaSqlCopied);
            Assert.True(result.Data.LoggerWritable);
            Assert.False(result.Data.EventBusRegistered);
        }
        finally
        {
            if (Directory.Exists(tempDir))
            {
                Directory.Delete(tempDir, recursive: true);
            }
        }
    }

    [Fact]
    public void ContractCatalogService_GetCatalog_ReturnsAll12FrozenInterfacesAndStage1Constants()
    {
        var service = new ContractCatalogService();
        var result = service.GetCatalog();

        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Data);

        var catalog = result.Data!;
        Assert.Equal("1.0.2-stage1", catalog.ContractVersion);
        Assert.Equal("1.0", catalog.EventEnvelopeSchemaVersion);
        Assert.Equal(ErrorCodes.All, catalog.ErrorCodes);
        Assert.Equal(ValidationRuleCodes.All, catalog.ValidationRuleCodes);
        Assert.Equal(DomainEventTypes.All, catalog.EventTypes);
        Assert.Equal(12, catalog.ServiceInterfaces.Count);

        var expectedInterfaces = new[]
        {
            nameof(IAppBootstrapService),
            nameof(IContractCatalogService),
            nameof(IDatabaseInitializer),
            nameof(IEventBus),
            nameof(IAppLogger),
            nameof(IDateProvider),
            nameof(IStudioService),
            nameof(IClientService),
            nameof(IProjectService),
            nameof(IInvoiceService),
            nameof(IPdfExportService),
            nameof(IDashboardService)
        };
        Assert.Equal(expectedInterfaces, catalog.ServiceInterfaces);
    }
}
