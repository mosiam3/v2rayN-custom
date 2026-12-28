using ServiceLib.Services;

namespace v2rayN.Views;

public partial class PingReportWindow
{
    public PingReportWindow() : this(new PingReportPreview())
    {
    }

    public PingReportWindow(PingReportPreview preview) : this(new PingReportViewModel(preview))
    {
    }

    public PingReportWindow(PingReportViewModel viewModel)
    {
        InitializeComponent();

        ViewModel = viewModel;

        Title = $"Send {viewModel.Preview.OperatorTitle} results";
        txtGroup.Text = viewModel.GroupTitle;
        txtOperator.Text = viewModel.OperatorLine;
        txtCounts.Text = viewModel.CountsLine;
        txtSkipped.Text = viewModel.SkippedLine;
        txtSkipped.Visibility = viewModel.HasSkipped ? Visibility.Visible : Visibility.Collapsed;

        btnSend.Click += (_, _) => DialogResult = true;
        btnCancel.Click += (_, _) => DialogResult = false;

        WindowsUtils.SetDarkBorder(this, AppManager.Instance.Config.UiItem.CurrentTheme);
    }
}
