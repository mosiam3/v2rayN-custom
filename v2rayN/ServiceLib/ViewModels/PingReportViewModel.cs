namespace ServiceLib.ViewModels;

/// <summary>
/// Read-only view model for the "send Real ping results" preview window.
/// The send itself runs in <see cref="ProfilesViewModel" />.
/// </summary>
public class PingReportViewModel
{
    public PingReportViewModel(PingReportPreview preview)
    {
        Preview = preview;
    }

    public PingReportPreview Preview { get; }

    public string GroupTitle => Preview.Group.IsNullOrEmpty() ? ResUI.AllGroupServers : Preview.Group;

    public string OperatorLine => $"Operator: {Preview.OperatorTitle}";

    public string CountsLine => $"Passed: {Preview.OkCount}    Failed: {Preview.FailCount}";

    public bool HasSkipped => Preview.Skipped > 0;

    public string SkippedLine => $"{Preview.Skipped} more results stay out (limit {PingReportService.MaxRows}).";
}
