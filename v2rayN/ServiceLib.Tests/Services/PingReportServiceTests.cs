namespace ServiceLib.Tests.Services;

public class PingReportServiceTests
{
    private const string Link = "vless://11111111-2222-3333-4444-555555555555@example.com:443?type=tcp";

    [Test]
    public async Task LinkIdFor_ShouldHashTheLinkWithoutItsName()
    {
        var expected = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(Link))).ToLowerInvariant();

        var withName = PingReportService.LinkIdFor($"{Link}#my server");
        var withoutName = PingReportService.LinkIdFor(Link);

        await withName.Should().BeEqualTo(expected);
        await withoutName.Should().BeEqualTo(expected);
    }

    [Test]
    [Arguments(null)]
    [Arguments("")]
    public async Task LinkIdFor_ShouldReturnEmptyForNoLink(string? link)
    {
        await PingReportService.LinkIdFor(link).Should().BeEqualTo(string.Empty);
    }

    [Test]
    public async Task BuildPreview_ShouldCountPassAndFailAndSkipUntested()
    {
        var preview = PingReportService.BuildPreview(
        [
            new() { Link = Link, Delay = 120 },
            new() { Link = $"{Link}#a" },
            new() { Link = "trojan://pw@other.example.com:443", Delay = -1 },
        ], "My group", PingReportService.OperatorAdsl);

        await preview.Rows.Count.Should().BeEqualTo(2);
        await preview.OkCount.Should().BeEqualTo(1);
        await preview.FailCount.Should().BeEqualTo(1);
        await preview.OperatorTitle.Should().BeEqualTo("ADSL");
        await preview.Rows[0].Ok.Should().BeTrue();
        await preview.Rows[0].LatencyMs.Should().BeEqualTo(120);
        await preview.Rows[1].Ok.Should().BeFalse();
        await preview.Rows[1].LatencyMs.Should().BeNull();
    }

    [Test]
    public async Task BuildPreview_ShouldKeepOneRowPerConfig()
    {
        var preview = PingReportService.BuildPreview(
        [
            new() { Link = Link, Delay = 100 },
            new() { Link = $"{Link}#other name", Delay = 200 },
        ], "g", PingReportService.OperatorIrancell);

        await preview.Rows.Count.Should().BeEqualTo(1);
        await preview.Rows[0].LatencyMs.Should().BeEqualTo(100);
    }

    [Test]
    public async Task BuildPreview_ShouldCapLatency()
    {
        var preview = PingReportService.BuildPreview(
        [
            new() { Link = Link, Delay = 999_999 },
        ], "g", PingReportService.OperatorHamrahAval);

        await preview.Rows[0].LatencyMs.Should().BeEqualTo(PingReportService.MaxLatencyMs);
    }

    [Test]
    public async Task BuildPreview_ShouldCapRowsAndCountTheRest()
    {
        var samples = Enumerable.Range(0, PingReportService.MaxRows + 5)
            .Select(i => new PingReportSample { Link = $"{Link}?n={i}", Delay = 50 })
            .ToList();

        var preview = PingReportService.BuildPreview(samples, "g", PingReportService.OperatorAdsl);

        await preview.Rows.Count.Should().BeEqualTo(PingReportService.MaxRows);
        await preview.Skipped.Should().BeEqualTo(5);
    }

    [Test]
    public async Task BuildJson_ShouldSendOnlyIdResultAndMeta()
    {
        var preview = PingReportService.BuildPreview(
        [
            new() { Link = Link, Delay = 120 },
            new() { Link = "trojan://pw@other.example.com:443", Delay = -1 },
        ], "My group", PingReportService.OperatorIrancell);

        var json = PingReportService.BuildJson(preview, 1_700_000_000_000);

        await json.Should().NotContain("vless://");
        await json.Should().NotContain("trojan://");
        await json.Should().NotContain("example.com");
        await json.Should().Contain("\"operator\":\"irancell\"");
        await json.Should().Contain("\"group\":\"My group\"");
        await json.Should().Contain("\"measuredAt\":1700000000000");
        await json.Should().Contain(PingReportService.LinkIdFor(Link));

        var body = JsonSerializer.Deserialize<PingReportBody>(json)!;
        await body.Results.Count.Should().BeEqualTo(2);
        await body.Results[0].LatencyMs.Should().BeEqualTo(120);
        await body.Results[1].LatencyMs.Should().BeNull();
    }

    [Test]
    public async Task BuildJson_ShouldLeaveOutAnEmptyGroup()
    {
        var preview = PingReportService.BuildPreview(
        [
            new() { Link = Link, Delay = 30 },
        ], "  ", PingReportService.OperatorAdsl);

        var json = PingReportService.BuildJson(preview, 1);

        await json.Should().Contain("\"group\":null");
    }

    [Test]
    [Arguments("adsl", true)]
    [Arguments("irancell", true)]
    [Arguments("hamrah-aval", true)]
    [Arguments("mci", false)]
    public async Task IsKnownOperator_ShouldAcceptOnlyTheThreeOperators(string key, bool expected)
    {
        await PingReportService.IsKnownOperator(key).Should().BeEqualTo(expected);
    }
}
