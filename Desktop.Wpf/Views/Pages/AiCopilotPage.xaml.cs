using System;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using SmartSupermarket.POS.Services;

namespace SmartSupermarket.POS.Views.Pages;

public partial class AiCopilotPage : Page
{
    private readonly ApiService _apiService = new();
    private CancellationTokenSource? _cts;
    private bool _isRunning = false;

    public AiCopilotPage()
    {
        InitializeComponent();
        DpRevenueStart.SelectedDate = DateTime.Today.AddDays(-7);
        DpRevenueEnd.SelectedDate = DateTime.Today;
    }

    private void SwitchTab(int idx)
    {
        PnlFilterForecast.Visibility = idx == 0 ? Visibility.Visible : Visibility.Collapsed;
        PnlFilterRevenue.Visibility = idx == 1 ? Visibility.Visible : Visibility.Collapsed;
        PnlFilterProducts.Visibility = idx == 2 ? Visibility.Visible : Visibility.Collapsed;

        BtnTabForecast.Style = (Style)FindResource(idx == 0 ? "TechPrimaryBtn" : "TechSecondaryBtn");
        BtnTabRevenue.Style = (Style)FindResource(idx == 1 ? "TechPrimaryBtn" : "TechSecondaryBtn");
        BtnTabProducts.Style = (Style)FindResource(idx == 2 ? "TechPrimaryBtn" : "TechSecondaryBtn");
    }

    private void BtnTabForecast_Click(object sender, RoutedEventArgs e) => SwitchTab(0);
    private void BtnTabRevenue_Click(object sender, RoutedEventArgs e) => SwitchTab(1);
    private void BtnTabProducts_Click(object sender, RoutedEventArgs e) => SwitchTab(2);

    private async Task ExecuteAiCallAsync(string endpoint, object payload, string loadingText)
    {
        if (_isRunning) return;
        if (!AuthService.CanManage)
        {
            TxtStatus.Text = "Chức năng này yêu cầu tài khoản quản lý hoặc quản trị viên.";
            return;
        }

        TxtAiEmpty.Visibility = Visibility.Collapsed;
        TxtAiResult.Visibility = Visibility.Visible;
        _isRunning = true;
        _cts?.Cancel();
        _cts = new CancellationTokenSource();

        BtnRunForecast.IsEnabled = false;
        BtnRunRevenue.IsEnabled = false;
        BtnRunProducts.IsEnabled = false;
        TxtStatus.Text = loadingText;
        TxtStatus.Foreground = (Brush)FindResource("Primary600Brush");
        TxtAiResult.Text = "Đang xử lý dữ liệu và tổng hợp báo cáo AI...";

        try
        {
            var (success, message, content) = await _apiService.RunAiEndpointAsync(endpoint, payload, _cts.Token);
            if (!success)
            {
                TxtStatus.Text = message;
                TxtStatus.Foreground = (Brush)FindResource("DangerBrush");
                TxtAiResult.Text = $"Không thể hoàn tất yêu cầu AI:\n{message}";
                return;
            }

            if (string.IsNullOrWhiteSpace(content))
            {
                TxtStatus.Text = "AI trả về kết quả trống.";
                TxtStatus.Foreground = (Brush)FindResource("WarningBrush");
                TxtAiResult.Text = "Không có dữ liệu phân tích phù hợp trong khoảng thời gian đã chọn.";
                return;
            }

            TxtStatus.Text = $"Hoàn tất lúc {DateTime.Now:HH:mm:ss}";
            TxtStatus.Foreground = (Brush)FindResource("SuccessBrush");
            TxtAiResult.Text = content;
        }
        finally
        {
            _isRunning = false;
            BtnRunForecast.IsEnabled = true;
            BtnRunRevenue.IsEnabled = true;
            BtnRunProducts.IsEnabled = true;
        }
    }

    private async void BtnRunForecast_Click(object sender, RoutedEventArgs e)
    {
        int days = int.TryParse(TxtForecastDays.Text?.Trim(), out int d) && d > 0 ? d : 30;
        await ExecuteAiCallAsync("/api/v1/ai/import-forecast", new { days = days }, "Đang chạy AI dự báo nhập hàng...");
    }

    private async void BtnRunRevenue_Click(object sender, RoutedEventArgs e)
    {
        var start = DpRevenueStart.SelectedDate ?? DateTime.Today.AddDays(-7);
        var end = DpRevenueEnd.SelectedDate ?? DateTime.Today;
        await ExecuteAiCallAsync("/api/v1/ai/revenue-report", new { startDate = start, endDate = end }, "Đang chạy AI báo cáo doanh thu...");
    }

    private async void BtnRunProducts_Click(object sender, RoutedEventArgs e)
    {
        int topN = int.TryParse(TxtProductTopN.Text?.Trim(), out int t) && t > 0 ? t : 10;
        int days = int.TryParse(TxtProductDays.Text?.Trim(), out int d) && d > 0 ? d : 30;
        await ExecuteAiCallAsync("/api/v1/ai/product-analysis", new { topN = topN, days = days }, "Đang chạy AI phân tích sản phẩm...");
    }
}
