using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using SmartSupermarket.POS.Models;
using SmartSupermarket.POS.Services;

namespace SmartSupermarket.POS.Views.Pages;

public partial class SettingsPage : Page
{
    private readonly ApiService _apiService = new();

    public SettingsPage()
    {
        InitializeComponent();
        Loaded += async (s, e) =>
        {
            LoadFromSettings(AppSettingsService.Current);
            await CheckApiConnectionAsync(showPopup: false);
        };
    }

    private void LoadFromSettings(PosSettingsModel cfg)
    {
        if (TxtStaffName != null) TxtStaffName.Text = AuthService.CurrentUser.FullName;
        if (TxtStaffUsername != null) TxtStaffUsername.Text = AuthService.CurrentUser.Username;

        foreach (ComboBoxItem item in CbPrinter.Items)
        {
            if (item.Content?.ToString() == cfg.PrinterName)
            {
                CbPrinter.SelectedItem = item;
                break;
            }
        }

        foreach (ComboBoxItem item in CbPaperSize.Items)
        {
            if (item.Tag?.ToString() == cfg.PaperSize)
            {
                CbPaperSize.SelectedItem = item;
                break;
            }
        }

        TxtVietQrBin.Text = cfg.VietQrBankBin;
        TxtVietQrAccount.Text = cfg.VietQrAccountNo == "0987654321" ? "" : cfg.VietQrAccountNo;
        TxtVietQrName.Text = cfg.VietQrAccountName;

        ChkBeep.IsChecked = cfg.BeepOnScan;
        ChkAutoDrawer.IsChecked = cfg.AutoOpenDrawer;
        ChkAutoPrint.IsChecked = cfg.AutoPrintReceipt;
        TxtApiUrl.Text = $"Địa chỉ dịch vụ: {cfg.ApiBaseUrl}";
        UpdateThemeButtons(cfg.Theme == "Dark");
    }

    private void UpdateThemeButtons(bool isDark)
    {
        BtnThemeLight.Style = (Style)FindResource(isDark ? "ThemeSegmentBtnInactive" : "ThemeSegmentBtnActive");
        BtnThemeDark.Style = (Style)FindResource(isDark ? "ThemeSegmentBtnActive" : "ThemeSegmentBtnInactive");
    }

    private void BtnThemeLight_Click(object sender, RoutedEventArgs e)
    {
        AppSettingsService.ApplyTheme("Light");
        UpdateThemeButtons(false);
    }

    private void BtnThemeDark_Click(object sender, RoutedEventArgs e)
    {
        AppSettingsService.ApplyTheme("Dark");
        UpdateThemeButtons(true);
    }

    private void BtnPrintTest_Click(object sender, RoutedEventArgs e)
    {
        var (success, message) = ReceiptPrintService.PrintTestPage();
        MessageBox.Show(
            message,
            success ? "In thử hóa đơn thành công" : "In thử hóa đơn",
            MessageBoxButton.OK,
            success ? MessageBoxImage.Information : MessageBoxImage.Warning);
    }

    private async void BtnCheckApi_Click(object sender, RoutedEventArgs e)
    {
        await CheckApiConnectionAsync(showPopup: true);
    }

    private async Task CheckApiConnectionAsync(bool showPopup)
    {
        TxtApiStatus.Text = "Đang kiểm tra kết nối máy chủ...";
        var (online, latencyMs, message) = await _apiService.CheckApiHealthAsync();

        TxtApiUrl.Text = $"Địa chỉ dịch vụ: {_apiService.BaseUrl}";
        TxtApiLatency.Text = online ? $"Độ trễ: {latencyMs}ms" : "Mất kết nối";
        TxtApiStatus.Text = online ? "Máy chủ hoạt động bình thường" : "Không thể kết nối máy chủ";
        TxtApiStatus.Foreground = (Brush)FindResource(online ? "SuccessBrush" : "DangerBrush");
        DotApiStatus.Fill = (Brush)FindResource(online ? "SuccessBrush" : "DangerBrush");

        if (showPopup)
        {
            MessageBox.Show(
                message,
                "Kiểm tra máy chủ API",
                MessageBoxButton.OK,
                online ? MessageBoxImage.Information : MessageBoxImage.Warning);
        }
    }

    private void BtnRestoreDefaults_Click(object sender, RoutedEventArgs e)
    {
        var result = MessageBox.Show(
            "Bạn có chắc chắn muốn khôi phục toàn bộ thiết lập về trạng thái mặc định ban đầu?",
            "Xác nhận khôi phục",
            MessageBoxButton.YesNo,
            MessageBoxImage.Question);

        if (result == MessageBoxResult.Yes)
        {
            var (ok, msg) = AppSettingsService.RestoreDefaults();
            LoadFromSettings(AppSettingsService.Current);
            MessageBox.Show(msg, ok ? "Khôi phục thành công" : "Lỗi", MessageBoxButton.OK, ok ? MessageBoxImage.Information : MessageBoxImage.Error);
        }
    }

    private void BtnSaveConfig_Click(object sender, RoutedEventArgs e)
    {
        var cfg = AppSettingsService.Current;
        cfg.PrinterName = (CbPrinter.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? cfg.PrinterName;
        cfg.PaperSize = (CbPaperSize.SelectedItem as ComboBoxItem)?.Tag?.ToString() ?? "K80";
        cfg.VietQrBankBin = TxtVietQrBin.Text.Trim();
        cfg.VietQrAccountNo = TxtVietQrAccount.Text.Trim();
        cfg.VietQrAccountName = TxtVietQrName.Text.Trim();
        cfg.BeepOnScan = ChkBeep.IsChecked == true;
        cfg.AutoOpenDrawer = ChkAutoDrawer.IsChecked == true;
        cfg.AutoPrintReceipt = ChkAutoPrint.IsChecked == true;

        var (ok, msg) = AppSettingsService.Save(cfg);
        MessageBox.Show(msg, ok ? "Lưu thiết lập" : "Lỗi", MessageBoxButton.OK, ok ? MessageBoxImage.Information : MessageBoxImage.Error);
    }
}
