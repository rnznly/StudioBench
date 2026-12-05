using System.Text.Json;
using System.Text.Json.Serialization;

namespace StudioBench.Services.Pdf;

/// <summary>
/// Immutable historical presentation payload stored in SQLite <c>Invoices.IssuedPresentationJson</c>
/// upon invoice issuance so later studio/client edits never rewrite issued PDFs.
/// </summary>
internal sealed class IssuedInvoicePresentation
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    [JsonPropertyName("schemaVersion")]
    public int SchemaVersion { get; set; } = 1;

    [JsonPropertyName("studioName")]
    public string StudioName { get; set; } = string.Empty;

    [JsonPropertyName("ownerName")]
    public string OwnerName { get; set; } = string.Empty;

    [JsonPropertyName("studioEmail")]
    public string? StudioEmail { get; set; }

    [JsonPropertyName("studioPhone")]
    public string? StudioPhone { get; set; }

    [JsonPropertyName("logoPath")]
    public string? LogoPath { get; set; }

    [JsonPropertyName("logoBytesBase64")]
    public string? LogoBytesBase64 { get; set; }

    [JsonPropertyName("paymentInstructions")]
    public string? PaymentInstructions { get; set; }

    [JsonPropertyName("clientName")]
    public string ClientName { get; set; } = string.Empty;

    [JsonPropertyName("clientCompany")]
    public string? ClientCompany { get; set; }

    [JsonPropertyName("clientEmail")]
    public string? ClientEmail { get; set; }

    [JsonPropertyName("clientPhone")]
    public string? ClientPhone { get; set; }

    [JsonPropertyName("projectTitle")]
    public string? ProjectTitle { get; set; }

    public string ToJson() => JsonSerializer.Serialize(this, JsonOptions);

    public static bool IsValidSnapshotJson(string? json, bool requireVersionAndClient = false)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return false;
        }

        try
        {
            using var doc = JsonDocument.Parse(json);
            if (doc.RootElement.ValueKind != JsonValueKind.Object)
            {
                return false;
            }

            if (!doc.RootElement.TryGetProperty("studioName", out var studioElem) ||
                studioElem.ValueKind != JsonValueKind.String ||
                string.IsNullOrWhiteSpace(studioElem.GetString()))
            {
                return false;
            }

            if (doc.RootElement.TryGetProperty("schemaVersion", out var versionElem))
            {
                if (versionElem.ValueKind != JsonValueKind.Number ||
                    !versionElem.TryGetInt32(out var version) ||
                    version < 1)
                {
                    return false;
                }
            }
            else if (requireVersionAndClient)
            {
                return false;
            }

            if (doc.RootElement.TryGetProperty("clientName", out var clientElem))
            {
                if (clientElem.ValueKind != JsonValueKind.String ||
                    (requireVersionAndClient && string.IsNullOrWhiteSpace(clientElem.GetString())))
                {
                    return false;
                }
            }
            else if (requireVersionAndClient)
            {
                return false;
            }

            if (doc.RootElement.TryGetProperty("logoBytesBase64", out var logoElem) &&
                logoElem.ValueKind != JsonValueKind.Null)
            {
                if (logoElem.ValueKind != JsonValueKind.String)
                {
                    return false;
                }

                var rawBase64 = logoElem.GetString();
                if (!string.IsNullOrWhiteSpace(rawBase64))
                {
                    _ = Convert.FromBase64String(rawBase64);
                }
            }

            return true;
        }
        catch (Exception ex) when (ex is JsonException or FormatException)
        {
            return false;
        }
    }

    public static IssuedInvoicePresentation FromJsonOrFallback(
        string? json,
        string fallbackStudioName,
        string fallbackClientName)
    {
        if (!string.IsNullOrWhiteSpace(json))
        {
            try
            {
                var parsed = JsonSerializer.Deserialize<IssuedInvoicePresentation>(json, JsonOptions);
                if (parsed is not null)
                {
                    if (string.IsNullOrWhiteSpace(parsed.StudioName))
                    {
                        parsed.StudioName = fallbackStudioName;
                    }

                    if (string.IsNullOrWhiteSpace(parsed.ClientName))
                    {
                        parsed.ClientName = fallbackClientName;
                    }

                    return parsed;
                }
            }
            catch (JsonException)
            {
            }
        }

        return new IssuedInvoicePresentation
        {
            StudioName = fallbackStudioName,
            ClientName = fallbackClientName
        };
    }
}
