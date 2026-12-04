using System.Globalization;
using Microsoft.Data.Sqlite;
using StudioBench.Contracts;
using StudioBench.Data;
using StudioBench.Data.Repositories;
using StudioBench.Models;
using StudioBench.Services.Validation;

namespace StudioBench.Services;

/// <summary>
/// Stage 1 + Stage 2 invoice lifecycle, gap-free numbering, draft editing,
/// safe voiding, overdue detection deduplication, and payment recording service.
/// </summary>
public sealed class InvoiceService : IInvoiceService
{
    private readonly InvoiceRepository _invoiceRepository;
    private readonly PaymentRepository _paymentRepository;
    private readonly IEventBus _eventBus;
    private readonly IDateProvider _dateProvider;
    private readonly IAppLogger? _logger;

    public InvoiceService(
        InvoiceRepository invoiceRepository,
        PaymentRepository paymentRepository,
        IEventBus eventBus,
        IDateProvider dateProvider,
        IAppLogger? logger = null)
    {
        _invoiceRepository = invoiceRepository ?? throw new ArgumentNullException(nameof(invoiceRepository));
        _paymentRepository = paymentRepository ?? throw new ArgumentNullException(nameof(paymentRepository));
        _eventBus = eventBus ?? throw new ArgumentNullException(nameof(eventBus));
        _dateProvider = dateProvider ?? throw new ArgumentNullException(nameof(dateProvider));
        _logger = logger;
    }

    public ServiceResult<IReadOnlyList<Invoice>> ListInvoices(InvoiceStatus? status = null, int? clientId = null)
    {
        try
        {
            var invoices = _invoiceRepository.ListInvoices(status, clientId);
            return ServiceResult<IReadOnlyList<Invoice>>.Ok(invoices);
        }
        catch (SqliteException ex) when (SqliteConnectionFactory.IsBusyOrLocked(ex))
        {
            _logger?.LogError("SQLite database locked listing invoices.", ex);
            return ServiceResult<IReadOnlyList<Invoice>>.Fail(
                ErrorCodes.DatabaseLocked,
                "The local workspace database is currently locked. Please try again.");
        }
        catch (SqliteException ex)
        {
            _logger?.LogError("SQLite error listing invoices.", ex);
            return ServiceResult<IReadOnlyList<Invoice>>.Fail(
                ErrorCodes.StorageIo,
                "Unable to list invoices.");
        }
    }

    public ServiceResult<Invoice> CreateInvoice(CreateInvoiceRequest request)
    {
        if (request is null)
        {
            return ServiceResult<Invoice>.Fail(
                ErrorCodes.ValidationFailed,
                "Invoice payload is required.");
        }

        var sanitized = InputSanitizer.Sanitize(request);
        var errors = InvoiceValidators.ValidateInvoiceRequest(sanitized, out var computedTotal);
        if (errors.Count > 0)
        {
            return ServiceResult<Invoice>.Fail(
                ErrorCodes.ValidationFailed,
                "Validation failed.",
                errors);
        }

        try
        {
            var outcome = _invoiceRepository.CreateInvoice(sanitized, computedTotal);
            if (MapWriteFailure(outcome, sanitized.ClientId, 0, out ServiceResult<Invoice>? failure))
            {
                return failure!;
            }

            var created = outcome.Invoice!;
            _eventBus.Publish(BuildInvoiceRecordEvent(DomainEventTypes.InvoiceRecordCreated, created));
            return ServiceResult<Invoice>.Ok(created);
        }
        catch (SqliteException ex) when (SqliteConnectionFactory.IsBusyOrLocked(ex))
        {
            _logger?.LogError("SQLite database locked creating invoice.", ex);
            return ServiceResult<Invoice>.Fail(
                ErrorCodes.DatabaseLocked,
                "The local workspace database is currently locked. Please try again.");
        }
        catch (SqliteException ex)
        {
            _logger?.LogError("SQLite error creating invoice.", ex);
            return ServiceResult<Invoice>.Fail(
                ErrorCodes.StorageIo,
                "Unable to create invoice.");
        }
    }

    public ServiceResult<Invoice> GetInvoiceById(int invoiceId)
    {
        try
        {
            var invoice = _invoiceRepository.GetById(invoiceId);
            if (invoice is null)
            {
                return ServiceResult<Invoice>.Fail(
                    ErrorCodes.NotFound,
                    $"Invoice {invoiceId} was not found.");
            }

            return ServiceResult<Invoice>.Ok(invoice);
        }
        catch (SqliteException ex) when (SqliteConnectionFactory.IsBusyOrLocked(ex))
        {
            _logger?.LogError($"SQLite database locked loading invoice {invoiceId}.", ex);
            return ServiceResult<Invoice>.Fail(
                ErrorCodes.DatabaseLocked,
                "The local workspace database is currently locked. Please try again.");
        }
        catch (SqliteException ex)
        {
            _logger?.LogError($"SQLite error loading invoice {invoiceId}.", ex);
            return ServiceResult<Invoice>.Fail(
                ErrorCodes.StorageIo,
                "Unable to load invoice.");
        }
    }

    public ServiceResult<Invoice> UpdateDraftInvoice(int invoiceId, CreateInvoiceRequest request)
    {
        if (request is null)
        {
            return ServiceResult<Invoice>.Fail(
                ErrorCodes.ValidationFailed,
                "Invoice payload is required.");
        }

        var sanitized = InputSanitizer.Sanitize(request);
        var errors = InvoiceValidators.ValidateInvoiceRequest(sanitized, out var computedTotal);
        if (errors.Count > 0)
        {
            return ServiceResult<Invoice>.Fail(
                ErrorCodes.ValidationFailed,
                "Validation failed.",
                errors);
        }

        try
        {
            var outcome = _invoiceRepository.UpdateDraftInvoice(invoiceId, sanitized, computedTotal);
            if (MapWriteFailure(outcome, sanitized.ClientId, invoiceId, out ServiceResult<Invoice>? failure))
            {
                return failure!;
            }

            var updated = outcome.Invoice!;
            _eventBus.Publish(BuildInvoiceRecordEvent(DomainEventTypes.InvoiceRecordUpdated, updated));

            if (updated.Status != InvoiceStatus.Draft)
            {
                _eventBus.Publish(BuildIssuedEvent(updated));
            }

            return ServiceResult<Invoice>.Ok(updated);
        }
        catch (SqliteException ex) when (SqliteConnectionFactory.IsBusyOrLocked(ex))
        {
            _logger?.LogError($"SQLite database locked updating draft invoice {invoiceId}.", ex);
            return ServiceResult<Invoice>.Fail(
                ErrorCodes.DatabaseLocked,
                "The local workspace database is currently locked. Please try again.");
        }
        catch (SqliteException ex)
        {
            _logger?.LogError($"SQLite error updating draft invoice {invoiceId}.", ex);
            return ServiceResult<Invoice>.Fail(
                ErrorCodes.StorageIo,
                "Unable to update draft invoice.");
        }
    }

    public ServiceResult<Invoice> IssueInvoice(int invoiceId)
    {
        try
        {
            var outcome = _invoiceRepository.IssueInvoice(invoiceId);
            if (outcome.InvoiceNotFound)
            {
                return ServiceResult<Invoice>.Fail(
                    ErrorCodes.NotFound,
                    $"Invoice {invoiceId} was not found.");
            }

            if (outcome.ClientNotFound)
            {
                return ServiceResult<Invoice>.Fail(
                    ErrorCodes.NotFound,
                    "Linked client was not found.");
            }

            if (outcome.InvalidStateTransition)
            {
                return ServiceResult<Invoice>.Fail(
                    ErrorCodes.InvalidStateTransition,
                    $"Only Draft invoices can be issued (current status: {outcome.PreviousStatus}).");
            }

            if (outcome.EmptyTotalForIssuance)
            {
                return ServiceResult<Invoice>.Fail(
                    ErrorCodes.InvoiceEmpty,
                    "Cannot issue an invoice with zero total amount.");
            }

            var issued = outcome.Invoice!;
            _eventBus.Publish(BuildIssuedEvent(issued));
            return ServiceResult<Invoice>.Ok(issued);
        }
        catch (SqliteException ex) when (SqliteConnectionFactory.IsBusyOrLocked(ex))
        {
            _logger?.LogError($"SQLite database locked issuing invoice {invoiceId}.", ex);
            return ServiceResult<Invoice>.Fail(
                ErrorCodes.DatabaseLocked,
                "The local workspace database is currently locked. Please try again.");
        }
        catch (SqliteException ex)
        {
            _logger?.LogError($"SQLite error issuing invoice {invoiceId}.", ex);
            return ServiceResult<Invoice>.Fail(
                ErrorCodes.StorageIo,
                "Unable to issue invoice.");
        }
    }

    public ServiceResult<Invoice> VoidInvoice(int invoiceId, string? reason = null)
    {
        var sanitizedReason = InputSanitizer.TrimOrNull(reason);
        var errors = InvoiceValidators.ValidateVoidReason(sanitizedReason);
        if (errors.Count > 0)
        {
            return ServiceResult<Invoice>.Fail(
                ErrorCodes.ValidationFailed,
                "Validation failed.",
                errors);
        }

        try
        {
            var outcome = _invoiceRepository.VoidInvoice(invoiceId, sanitizedReason);
            if (outcome.InvoiceNotFound)
            {
                return ServiceResult<Invoice>.Fail(
                    ErrorCodes.NotFound,
                    $"Invoice {invoiceId} was not found.");
            }

            if (outcome.InvalidStateTransition)
            {
                return ServiceResult<Invoice>.Fail(
                    ErrorCodes.InvalidStateTransition,
                    "Only Draft, Unpaid, or Overdue invoices with zero recorded payments can be voided.");
            }

            var voided = outcome.Invoice!;
            _eventBus.Publish(new DomainEventEnvelope
            {
                EventId = Guid.NewGuid(),
                EventType = DomainEventTypes.InvoiceStatusVoided,
                OccurredAt = _dateProvider.UtcNow,
                Source = DomainEventSources.InvoiceService,
                Payload = new Dictionary<string, object?>
                {
                    ["invoiceId"] = voided.Id,
                    ["invoiceNumber"] = voided.InvoiceNumber,
                    ["previousStatus"] = outcome.PreviousStatus!.Value.ToString(),
                    ["newStatus"] = InvoiceStatus.Void.ToString(),
                    ["reason"] = voided.VoidReason
                }
            });

            return ServiceResult<Invoice>.Ok(voided);
        }
        catch (SqliteException ex) when (SqliteConnectionFactory.IsBusyOrLocked(ex))
        {
            _logger?.LogError($"SQLite database locked voiding invoice {invoiceId}.", ex);
            return ServiceResult<Invoice>.Fail(
                ErrorCodes.DatabaseLocked,
                "The local workspace database is currently locked. Please try again.");
        }
        catch (SqliteException ex)
        {
            _logger?.LogError($"SQLite error voiding invoice {invoiceId}.", ex);
            return ServiceResult<Invoice>.Fail(
                ErrorCodes.StorageIo,
                "Unable to void invoice.");
        }
    }

    public ServiceResult<IReadOnlyList<Payment>> ListInvoicePayments(int invoiceId)
    {
        try
        {
            var payments = _paymentRepository.ListInvoicePayments(invoiceId);
            if (payments is null)
            {
                return ServiceResult<IReadOnlyList<Payment>>.Fail(
                    ErrorCodes.NotFound,
                    $"Invoice {invoiceId} was not found.");
            }

            return ServiceResult<IReadOnlyList<Payment>>.Ok(payments);
        }
        catch (SqliteException ex) when (SqliteConnectionFactory.IsBusyOrLocked(ex))
        {
            _logger?.LogError($"SQLite database locked loading payments for invoice {invoiceId}.", ex);
            return ServiceResult<IReadOnlyList<Payment>>.Fail(
                ErrorCodes.DatabaseLocked,
                "The local workspace database is currently locked. Please try again.");
        }
        catch (SqliteException ex)
        {
            _logger?.LogError($"SQLite error loading payments for invoice {invoiceId}.", ex);
            return ServiceResult<IReadOnlyList<Payment>>.Fail(
                ErrorCodes.StorageIo,
                "Unable to load invoice payments.");
        }
    }

    public ServiceResult<Invoice> RecordPayment(int invoiceId, RecordPaymentRequest request)
    {
        if (request is null)
        {
            return ServiceResult<Invoice>.Fail(
                ErrorCodes.ValidationFailed,
                "Payment payload is required.");
        }

        var sanitized = InputSanitizer.Sanitize(request);
        var errors = InvoiceValidators.ValidatePaymentRequest(sanitized);
        if (errors.Count > 0)
        {
            return ServiceResult<Invoice>.Fail(
                ErrorCodes.ValidationFailed,
                "Validation failed.",
                errors);
        }

        try
        {
            var outcome = _invoiceRepository.RecordPayment(invoiceId, sanitized);
            if (outcome.InvoiceNotFound)
            {
                return ServiceResult<Invoice>.Fail(
                    ErrorCodes.NotFound,
                    $"Invoice {invoiceId} was not found.");
            }

            if (outcome.InvalidStateTransition)
            {
                return ServiceResult<Invoice>.Fail(
                    ErrorCodes.InvalidStateTransition,
                    $"Payments cannot be logged when invoice status is {outcome.PreviousStatus}.");
            }

            if (outcome.OverpaymentNotAllowed)
            {
                return ServiceResult<Invoice>.Fail(
                    ErrorCodes.OverpaymentNotAllowed,
                    "Payment amount exceeds the remaining invoice balance.");
            }

            var updated = outcome.Invoice!;
            var payment = outcome.RecordedPayment!;

            _eventBus.Publish(new DomainEventEnvelope
            {
                EventId = Guid.NewGuid(),
                EventType = DomainEventTypes.InvoicePaymentRecorded,
                OccurredAt = _dateProvider.UtcNow,
                Source = DomainEventSources.InvoiceService,
                Payload = new Dictionary<string, object?>
                {
                    ["paymentId"] = payment.Id,
                    ["invoiceId"] = updated.Id,
                    ["invoiceNumber"] = updated.InvoiceNumber,
                    ["amountPaid"] = payment.AmountPaid,
                    ["remainingBalance"] = updated.RemainingBalance,
                    ["newStatus"] = updated.Status.ToString(),
                    ["isOverdue"] = updated.IsOverdue,
                    ["paymentMethod"] = payment.PaymentMethod.ToString(),
                    ["referenceNo"] = payment.ReferenceNo,
                    ["paymentDate"] = payment.PaymentDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                    ["totalAmountPaid"] = updated.AmountPaid
                }
            });

            if (updated.RemainingBalance == 0.00m)
            {
                _eventBus.Publish(new DomainEventEnvelope
                {
                    EventId = Guid.NewGuid(),
                    EventType = DomainEventTypes.InvoiceStatusPaidInFull,
                    OccurredAt = _dateProvider.UtcNow,
                    Source = DomainEventSources.InvoiceService,
                    Payload = new Dictionary<string, object?>
                    {
                        ["invoiceId"] = updated.Id,
                        ["invoiceNumber"] = updated.InvoiceNumber,
                        ["totalAmount"] = updated.TotalAmount,
                        ["paidAtDate"] = payment.PaymentDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                        ["clientId"] = updated.ClientId
                    }
                });
            }

            return ServiceResult<Invoice>.Ok(updated);
        }
        catch (SqliteException ex) when (SqliteConnectionFactory.IsBusyOrLocked(ex))
        {
            _logger?.LogError($"SQLite database locked recording payment on invoice {invoiceId}.", ex);
            return ServiceResult<Invoice>.Fail(
                ErrorCodes.DatabaseLocked,
                "The local workspace database is currently locked. Please try again.");
        }
        catch (SqliteException ex)
        {
            _logger?.LogError($"SQLite error recording payment on invoice {invoiceId}.", ex);
            return ServiceResult<Invoice>.Fail(
                ErrorCodes.StorageIo,
                "Unable to record invoice payment.");
        }
    }

    public ServiceResult<int> RefreshOverdueStatuses()
    {
        try
        {
            var (updatedCount, alerts) = _invoiceRepository.RefreshOverdueStatuses();
            foreach (var alert in alerts)
            {
                _eventBus.Publish(new DomainEventEnvelope
                {
                    EventId = Guid.NewGuid(),
                    EventType = DomainEventTypes.InvoiceStatusOverdueDetected,
                    OccurredAt = _dateProvider.UtcNow,
                    Source = DomainEventSources.InvoiceService,
                    Payload = new Dictionary<string, object?>
                    {
                        ["invoiceId"] = alert.InvoiceId,
                        ["invoiceNumber"] = alert.InvoiceNumber,
                        ["clientId"] = alert.ClientId,
                        ["dueDate"] = alert.DueDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                        ["remainingBalance"] = alert.RemainingBalance,
                        ["status"] = alert.Status.ToString(),
                        ["detectedOnDate"] = alert.DetectedOnDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
                    }
                });
            }

            return ServiceResult<int>.Ok(updatedCount);
        }
        catch (SqliteException ex) when (SqliteConnectionFactory.IsBusyOrLocked(ex))
        {
            _logger?.LogError("SQLite database locked refreshing overdue invoices.", ex);
            return ServiceResult<int>.Fail(
                ErrorCodes.DatabaseLocked,
                "The local workspace database is currently locked. Please try again.");
        }
        catch (SqliteException ex)
        {
            _logger?.LogError("SQLite error refreshing overdue invoices.", ex);
            return ServiceResult<int>.Fail(
                ErrorCodes.StorageIo,
                "Unable to refresh overdue invoice statuses.");
        }
    }

    private static bool MapWriteFailure(
        InvoiceWriteOutcome outcome,
        int clientId,
        int invoiceId,
        out ServiceResult<Invoice>? failure)
    {
        if (outcome.InvoiceNotFound)
        {
            failure = ServiceResult<Invoice>.Fail(
                ErrorCodes.NotFound,
                $"Invoice {invoiceId} was not found.");
            return true;
        }

        if (outcome.ClientNotFound)
        {
            failure = ServiceResult<Invoice>.Fail(
                ErrorCodes.NotFound,
                $"Client {clientId} was not found.");
            return true;
        }

        if (outcome.ClientArchived)
        {
            failure = ServiceResult<Invoice>.Fail(
                ErrorCodes.InvalidStateTransition,
                "Invoices cannot target an archived client.");
            return true;
        }

        if (outcome.InvalidProjectReference)
        {
            failure = ServiceResult<Invoice>.Fail(
                ErrorCodes.ValidationFailed,
                "Validation failed.",
                [
                    new FieldError
                    {
                        Field = "projectId",
                        Rule = ValidationRuleCodes.Range,
                        Message = "Selected project does not belong to the chosen client."
                    }
                ]);
            return true;
        }

        if (outcome.EmptyTotalForIssuance)
        {
            failure = ServiceResult<Invoice>.Fail(
                ErrorCodes.InvoiceEmpty,
                "Cannot issue an invoice with zero total amount.");
            return true;
        }

        if (outcome.InvalidStateTransition)
        {
            failure = ServiceResult<Invoice>.Fail(
                ErrorCodes.InvalidStateTransition,
                "Only Draft invoices can be edited.");
            return true;
        }

        if (outcome.DuplicateInvoiceNumber)
        {
            failure = ServiceResult<Invoice>.Fail(
                ErrorCodes.DuplicateInvoiceNo,
                "Generated invoice number conflicted with an existing invoice.");
            return true;
        }

        failure = null;
        return false;
    }

    private DomainEventEnvelope BuildInvoiceRecordEvent(string eventType, Invoice invoice) =>
        new()
        {
            EventId = Guid.NewGuid(),
            EventType = eventType,
            OccurredAt = _dateProvider.UtcNow,
            Source = DomainEventSources.InvoiceService,
            Payload = new Dictionary<string, object?>
            {
                ["invoiceId"] = invoice.Id,
                ["invoiceNumber"] = invoice.InvoiceNumber,
                ["clientId"] = invoice.ClientId,
                ["status"] = invoice.Status.ToString(),
                ["totalAmount"] = invoice.TotalAmount,
                ["dueDate"] = invoice.DueDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                ["projectId"] = invoice.ProjectId
            }
        };

    private DomainEventEnvelope BuildIssuedEvent(Invoice issued) =>
        new()
        {
            EventId = Guid.NewGuid(),
            EventType = DomainEventTypes.InvoiceStatusIssued,
            OccurredAt = _dateProvider.UtcNow,
            Source = DomainEventSources.InvoiceService,
            Payload = new Dictionary<string, object?>
            {
                ["invoiceId"] = issued.Id,
                ["invoiceNumber"] = issued.InvoiceNumber,
                ["previousStatus"] = InvoiceStatus.Draft.ToString(),
                ["newStatus"] = issued.Status.ToString(),
                ["totalAmount"] = issued.TotalAmount,
                ["dueDate"] = issued.DueDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
            }
        };
}
