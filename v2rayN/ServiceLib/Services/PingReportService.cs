namespace ServiceLib.Services;

/// <summary>
/// Sends local Real-ping results to the VPN Config Hub.
/// Only a hash of the share link goes out, never the link itself.
/// </summary>
public class PingReportService
{
    public const string Endpoint = "https://code-ara.ir/vpn/api/report";
    public const string OperatorAdsl = "adsl";
    public const string OperatorIrancell = "irancell";
    public const string OperatorHamrahAval = "hamrah-aval";
    public const int MaxRows = 300;
    public const int MaxLatencyMs = 60_000;

    private static readonly string _tag = "PingReportService";
    private static readonly HttpClient _httpClient = new() { Timeout = TimeSpan.FromSeconds(25) };

    /// <summary>Public, non-secret id for a share link: sha256 of the link without its "#name".</summary>
    public static string LinkIdFor(string? link)
    {
        if (link.IsNullOrEmpty())
        {
            return string.Empty;
        }
        var plain = link.Split('#')[0];
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(plain));
        return Convert.ToHexString(bytes).ToLowerInvariant();
    }

    public static string OperatorTitle(string operatorKey)
    {
        return operatorKey switch
        {
            OperatorAdsl => "ADSL",
            OperatorIrancell => "Irancell",
            OperatorHamrahAval => "HamrahAval",
            _ => operatorKey,
        };
    }

    public static bool IsKnownOperator(string operatorKey)
    {
        return operatorKey is OperatorAdsl or OperatorIrancell or OperatorHamrahAval;
    }

    /// <summary>
    /// Turn measured profiles into rows for one operator.
    /// A positive delay is a pass. A negative delay is a fail.
    /// A zero delay means "not tested", so it is left out.
    /// </summary>
    public static PingReportPreview BuildPreview(IEnumerable<PingReportSample> samples, string group, string operatorKey)
    {
        var preview = new PingReportPreview
        {
            Group = (group ?? string.Empty).Trim(),
            Operator = operatorKey,
            OperatorTitle = OperatorTitle(operatorKey),
        };

        var seen = new HashSet<string>();
        foreach (var sample in samples)
        {
            var linkId = LinkIdFor(sample.Link);
            if (linkId.Length == 0 || sample.Delay == 0 || !seen.Add(linkId))
            {
                continue;
            }
            if (preview.Rows.Count >= MaxRows)
            {
                preview.Skipped++;
                continue;
            }

            var ok = sample.Delay > 0;
            preview.Rows.Add(new PingReportRow
            {
                LinkId = linkId,
                Ok = ok,
                LatencyMs = ok ? Math.Min(sample.Delay, MaxLatencyMs) : null,
            });
        }

        return preview;
    }

    public static string BuildJson(PingReportPreview preview, long measuredAt)
    {
        var body = new PingReportBody
        {
            Client = $"v2rayN-custom/{Utils.GetVersionInfo()}",
            Group = preview.Group.IsNullOrEmpty() ? null : preview.Group,
            Operator = preview.Operator,
            MeasuredAt = measuredAt,
            Results = preview.Rows,
        };
        return JsonSerializer.Serialize(body);
    }

    /// <summary>Post the rows and return a message for the user.</summary>
    public async Task<PingReportSendResult> SendAsync(PingReportPreview preview, CancellationToken ct = default)
    {
        if (preview.Rows.Count == 0)
        {
            return new() { Success = false, Message = "No Real ping result to send." };
        }
        if (!IsKnownOperator(preview.Operator))
        {
            return new() { Success = false, Message = "Unknown operator." };
        }

        try
        {
            var json = BuildJson(preview, DateTimeOffset.UtcNow.ToUnixTimeMilliseconds());
            using var content = new StringContent(json, Encoding.UTF8, "application/json");
            using var response = await _httpClient.PostAsync(Endpoint, content, ct);
            var text = await response.Content.ReadAsStringAsync(ct);

            if (!response.IsSuccessStatusCode)
            {
                Logging.SaveLog($"{_tag} send failed: {(int)response.StatusCode} {text}");
                return new() { Success = false, Message = $"The hub refused the results ({(int)response.StatusCode})." };
            }

            var result = JsonUtils.Deserialize<PingReportResponse>(text);
            var saved = result?.Saved ?? 0;
            return new()
            {
                Success = true,
                Saved = saved,
                Message = $"Sent {saved} result{(saved == 1 ? string.Empty : "s")} for {preview.OperatorTitle}.",
            };
        }
        catch (Exception ex)
        {
            Logging.SaveLog(_tag, ex);
            return new() { Success = false, Message = "Cannot reach the hub. Check your connection." };
        }
    }
}

/// <summary>One local measurement: the share link and its last delay in ms.</summary>
public sealed class PingReportSample
{
    public string? Link { get; init; }
    public int Delay { get; init; }
}

public sealed class PingReportRow
{
    [JsonPropertyName("linkId")]
    public string LinkId { get; set; } = string.Empty;

    [JsonPropertyName("ok")]
    public bool Ok { get; set; }

    [JsonPropertyName("latencyMs")]
    public int? LatencyMs { get; set; }
}

public sealed class PingReportPreview
{
    public string Group { get; set; } = string.Empty;
    public string Operator { get; set; } = string.Empty;
    public string OperatorTitle { get; set; } = string.Empty;
    public List<PingReportRow> Rows { get; } = [];
    public int Skipped { get; set; }

    [JsonIgnore]
    public int OkCount => Rows.Count(row => row.Ok);

    [JsonIgnore]
    public int FailCount => Rows.Count - OkCount;
}

public sealed class PingReportBody
{
    [JsonPropertyName("client")]
    public string Client { get; set; } = string.Empty;

    [JsonPropertyName("group")]
    public string? Group { get; set; }

    [JsonPropertyName("operator")]
    public string Operator { get; set; } = string.Empty;

    [JsonPropertyName("measuredAt")]
    public long MeasuredAt { get; set; }

    [JsonPropertyName("results")]
    public List<PingReportRow> Results { get; set; } = [];
}

public sealed class PingReportResponse
{
    [JsonPropertyName("ok")]
    public bool Ok { get; set; }

    [JsonPropertyName("saved")]
    public int Saved { get; set; }

    [JsonPropertyName("skipped")]
    public int Skipped { get; set; }
}

public sealed class PingReportSendResult
{
    public bool Success { get; set; }
    public int Saved { get; set; }
    public string Message { get; set; } = string.Empty;
}
