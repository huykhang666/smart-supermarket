using System;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using SmartSupermarket.POS.Models;
using SmartSupermarket.POS.Services;
using SmartSupermarket.POS.Views.Windows;

namespace SmartSupermarket.POS.Views.Pages;

public partial class StaffShiftPage : Page
{
    private readonly ApiService _apiService = new();
    private ShiftSessionInfo? _currentShift;

    public StaffShiftPage()
    {
        InitializeComponent();
        Loaded += async (s, e) => await LoadCurrentShiftAsync();
    }

    private async Task LoadCurrentShiftAsync()
    {
        TxtLoadingStatus.Text = "Đang đồng bộ dữ liệu ca làm việc...";
        var (success, message, shift) = await _apiService.GetCurrentShiftAsync(AuthService.CurrentUser.UserId);

        if (!success)
        {
            TxtLoadingStatus.Text = message;
            return;
        }

        _currentShift = shift;
        PosSessionState.CurrentShift = shift;
        PosSessionState.NotifyStateChanged();

        if (shift != null && string.Equals(shift.Status, "Open", StringComparison.OrdinalIgnoreCase))
        {
            TxtShiftStatus.Text = $"CA #{shift.SessionId} • ĐANG MỞ";
            TxtShiftStatus.Foreground = (Brush)FindResource("SuccessBrush");
            BadgeShiftState.Background = (Brush)FindResource("SuccessBgBrush");
            BadgeShiftState.BorderBrush = new SolidColorBrush(Color.FromRgb(167, 243, 208));

            TxtShiftMeta.Text = $"{shift.EmployeeName} • Quầy {shift.WorkstationName}";
            PnlOpenShift.Visibility = Visibility.Collapsed;
            PnlActiveShiftSummary.Visibility = Visibility.Visible;

            TxtStartTime.Text = shift.StartTime.ToString("HH:mm dd/MM");
            TxtInitialCashVal.Text = $"{shift.InitialCash:N0} đ";
            TxtExpectedCashVal.Text = $"{shift.ExpectedCash:N0} đ";

            TxtTotalRevenue.Text = $"{shift.TotalRevenue:N0} đ";
            TxtCashRevenue.Text = $"{shift.CashSalesAmount:N0} đ";
            TxtQrRevenue.Text = $"{shift.QrSalesAmount:N0} đ";
            TxtCardRevenue.Text = $"{shift.CardSalesAmount:N0} đ";

            BtnCloseShift.IsEnabled = true;
            BtnPrintZReport.IsEnabled = true;

            var (ordersLoaded, ordersError, orders) = await _apiService.GetShiftOrdersAsync(shift.SessionId);
            if (!ordersLoaded)
            {
                DgvShiftOrders.ItemsSource = null;
                TxtShiftOrdersTitle.Text = "Danh sách đơn hàng trong ca";
                TxtLoadingStatus.Text = ordersError;
                return;
            }
            DgvShiftOrders.ItemsSource = orders;
            TxtShiftOrdersTitle.Text = $"Danh sách đơn hàng trong ca ({orders.Count} đơn)";
            TxtLoadingStatus.Text = $"Cập nhật lúc {DateTime.Now:HH:mm:ss}";
        }
        else
        {
            TxtShiftStatus.Text = "CHƯA MỞ CA";
            TxtShiftStatus.Foreground = (Brush)FindResource("DangerBrush");
            BadgeShiftState.Background = (Brush)FindResource("DangerBgBrush");
            BadgeShiftState.BorderBrush = new SolidColorBrush(Color.FromRgb(254, 202, 202));

            TxtShiftMeta.Text = $"Nhân viên: {AuthService.CurrentUser.FullName} • Vui lòng nhập tiền đầu ca để bắt đầu";
            PnlOpenShift.Visibility = Visibility.Visible;
            PnlActiveShiftSummary.Visibility = Visibility.Collapsed;

            TxtTotalRevenue.Text = "0 đ";
            TxtCashRevenue.Text = "0 đ";
            TxtQrRevenue.Text = "0 đ";
            TxtCardRevenue.Text = "0 đ";
            DgvShiftOrders.ItemsSource = null;
            TxtShiftOrdersTitle.Text = "Danh sách đơn hàng trong ca (0 đơn)";

            BtnCloseShift.IsEnabled = false;
            BtnPrintZReport.IsEnabled = false;
            TxtLoadingStatus.Text = "Sẵn sàng mở ca mới";
        }
    }

    private async void BtnOpenShift_Click(object sender, RoutedEventArgs e)
    {
        string raw = (TxtInitialCash.Text ?? "").Replace(",", "").Replace(".", "").Trim();
        if (!decimal.TryParse(raw, out decimal initialCash) || initialCash < 0)
        {
            MessageBox.Show("Số tiền đầu ca không hợp lệ.", "Mở ca", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        BtnOpenShift.IsEnabled = false;
        BtnOpenShift.Content = "Đang mở ca...";
        TxtLoadingStatus.Text = "Đang gửi yêu cầu mở ca...";

        try
        {
            var (success, message, _) = await _apiService.OpenShiftAsync(AuthService.CurrentUser.UserId, initialCash, Environment.MachineName);
            if (!success)
            {
                MessageBox.Show(message, "Lỗi mở ca", MessageBoxButton.OK, MessageBoxImage.Error);
                TxtLoadingStatus.Text = message;
                return;
            }

            await LoadCurrentShiftAsync();
            MessageBox.Show("Đã mở ca làm việc thành công!", "Mở ca", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        finally
        {
            BtnOpenShift.IsEnabled = true;
            BtnOpenShift.Content = "Mở ca làm việc";
        }
    }

    public async void OpenCloseShiftDialog()
    {
        await LoadCurrentShiftAsync();
        if (_currentShift == null)
        {
            MessageBox.Show("Hiện chưa có ca làm việc nào đang mở để chốt ca.", "Thông báo", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        var dlg = new ShiftCloseSummaryDialog(_currentShift)
        {
            Owner = Window.GetWindow(this)
        };
        if (dlg.ShowDialog() == true)
        {
            await LoadCurrentShiftAsync();
        }
    }

    private void BtnCloseShift_Click(object sender, RoutedEventArgs e) => OpenCloseShiftDialog();

    private void BtnPrintZ_Click(object sender, RoutedEventArgs e)
    {
        if (_currentShift == null) return;
        var (ok, msg) = ReceiptPrintService.PrintShiftZReport(_currentShift);
        if (!ok)
            MessageBox.Show(msg, "In Báo cáo Z", MessageBoxButton.OK, MessageBoxImage.Warning);
    }

    private async void BtnRefresh_Click(object sender, RoutedEventArgs e) => await LoadCurrentShiftAsync();
}
