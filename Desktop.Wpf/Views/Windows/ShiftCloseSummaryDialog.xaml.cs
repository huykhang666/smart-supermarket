using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using SmartSupermarket.POS.Models;
using SmartSupermarket.POS.Services;
using Wpf.Ui.Controls;

namespace SmartSupermarket.POS.Views.Windows;

public partial class ShiftCloseSummaryDialog : FluentWindow
{
    private readonly ApiService _apiService = new();
    private ShiftSessionInfo _shift;
    private decimal _actualCash;
    private decimal _difference;
    private bool _isSubmitting = false;

    public ShiftSessionInfo? ClosedShift { get; private set; }

    public ShiftCloseSummaryDialog(ShiftSessionInfo shift)
    {
        InitializeComponent();
        _shift = shift;

        TxtTitleBar.Text = $"Đối Soát & Chốt Ca #{shift.SessionId} • {shift.EmployeeName}";
        TxtCashSales.Text = $"{shift.CashSalesAmount:N0} đ";
        TxtQrSales.Text = $"{shift.QrSalesAmount:N0} đ";
        TxtCardSales.Text = $"{shift.CardSalesAmount:N0} đ";
        TxtOrdersTitle.Text = $"Danh sách đơn hàng trong ca ({shift.TotalOrdersCount} đơn)";
        TxtInitialAndCash.Text = $"Đầu ca: {shift.InitialCash:N0} đ • Thu tiền mặt: {shift.CashSalesAmount:N0} đ";
        TxtExpectedCash.Text = $"{shift.ExpectedCash:N0} đ";

        TxtActualCash.Text = $"{shift.ExpectedCash:N0}";
        RecalculateDiff();

        Loaded += async (s, e) => await LoadOrdersAsync();
    }

    private async Task LoadOrdersAsync()
    {
        var (success, message, orders) = await _apiService.GetShiftOrdersAsync(_shift.SessionId);
        if (!success)
        {
            TxtStatusMessage.Text = message;
            return;
        }
        DgvShiftOrders.ItemsSource = orders;
        TxtOrdersTitle.Text = $"Danh sách đơn hàng trong ca ({orders.Count} đơn)";
    }

    private void TxtActualCash_TextChanged(object sender, TextChangedEventArgs e) => RecalculateDiff();

    private void RecalculateDiff()
    {
        if (TxtActualCash == null || TxtDifference == null) return;

        string raw = (TxtActualCash.Text ?? "").Replace(",", "").Replace(".", "").Replace("đ", "").Trim();
        if (!decimal.TryParse(raw, out _actualCash)) _actualCash = 0;

        _difference = _actualCash - _shift.ExpectedCash;
        TxtDifference.Text = _difference == 0 ? "0 đ (Khớp két)" : $"{_difference:+#,##0;-#,##0;0} đ";

        if (_difference == 0)
        {
            TxtDifference.Foreground = (Brush)FindResource("SuccessBrush");
            BorderDiffBox.Background = (Brush)FindResource("SuccessBgBrush");
            PnlDiscrepancy.Visibility = Visibility.Collapsed;
        }
        else
        {
            TxtDifference.Foreground = (Brush)FindResource("DangerBrush");
            BorderDiffBox.Background = (Brush)FindResource("DangerBgBrush");
            PnlDiscrepancy.Visibility = Visibility.Visible;
        }
    }

    private async void BtnConfirmClose_Click(object sender, RoutedEventArgs e)
    {
        if (_isSubmitting) return;

        string? reason = null;
        string? explanation = null;

        if (_difference != 0)
        {
            reason = (CbReason.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "Chênh lệch két tiền";
            explanation = TxtExplanation.Text?.Trim();
            if (string.IsNullOrWhiteSpace(explanation))
            {
                TxtStatusMessage.Text = "Vui lòng nhập giải trình chi tiết khi tiền thực tế chênh lệch với hệ thống.";
                TxtStatusMessage.Foreground = (Brush)FindResource("DangerBrush");
                TxtExplanation.Focus();
                return;
            }
            if (ChkCompensation.IsChecked == true)
            {
                explanation = $"[NV xác nhận bù chênh lệch] {explanation}";
            }
        }

        _isSubmitting = true;
        BtnConfirmClose.IsEnabled = false;
        BtnConfirmClose.Content = "Đang chốt ca...";
        TxtStatusMessage.Text = "Đang gửi dữ liệu đối soát lên máy chủ...";
        TxtStatusMessage.Foreground = (Brush)FindResource("Primary600Brush");

        try
        {
            var (success, message, closed) = await _apiService.CloseShiftAsync(
                _shift.SessionId,
                _actualCash,
                reason,
                TxtManagerPin.Text?.Trim(),
                explanation);

            if (!success)
            {
                TxtStatusMessage.Text = message;
                TxtStatusMessage.Foreground = (Brush)FindResource("DangerBrush");
                System.Windows.MessageBox.Show(message, "Lỗi chốt ca", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Error);
                return;
            }

            ClosedShift = closed ?? new ShiftSessionInfo
            {
                SessionId = _shift.SessionId,
                ShiftName = _shift.ShiftName,
                EmployeeName = _shift.EmployeeName,
                WorkstationName = _shift.WorkstationName,
                StartTime = _shift.StartTime,
                EndTime = DateTime.Now,
                InitialCash = _shift.InitialCash,
                TotalOrdersCount = _shift.TotalOrdersCount,
                CashSalesAmount = _shift.CashSalesAmount,
                QrSalesAmount = _shift.QrSalesAmount,
                CardSalesAmount = _shift.CardSalesAmount,
                TotalRevenue = _shift.TotalRevenue,
                ExpectedCash = _shift.ExpectedCash,
                ActualCash = _actualCash,
                DifferenceAmount = _difference,
                DiscrepancyReason = reason,
                Status = "Closed"
            };

            PosSessionState.CurrentShift = null;
            PosSessionState.NotifyStateChanged();

            var askPrint = System.Windows.MessageBox.Show(
                "Chốt ca làm việc thành công!\nBạn có muốn in Báo cáo Z (Z-Report) ngay bây giờ không?",
                "Chốt ca thành công",
                System.Windows.MessageBoxButton.YesNo,
                System.Windows.MessageBoxImage.Information);

            if (askPrint == System.Windows.MessageBoxResult.Yes)
            {
                ReceiptPrintService.PrintShiftZReport(ClosedShift);
            }

            DialogResult = true;
            Close();
        }
        finally
        {
            _isSubmitting = false;
            BtnConfirmClose.IsEnabled = true;
            BtnConfirmClose.Content = "Xác nhận chốt ca";
        }
    }

    private void BtnPrintZ_Click(object sender, RoutedEventArgs e)
    {
        var previewShift = new ShiftSessionInfo
        {
            SessionId = _shift.SessionId,
            ShiftName = _shift.ShiftName,
            EmployeeName = _shift.EmployeeName,
            WorkstationName = _shift.WorkstationName,
            StartTime = _shift.StartTime,
            EndTime = DateTime.Now,
            InitialCash = _shift.InitialCash,
            TotalOrdersCount = _shift.TotalOrdersCount,
            CashSalesAmount = _shift.CashSalesAmount,
            QrSalesAmount = _shift.QrSalesAmount,
            CardSalesAmount = _shift.CardSalesAmount,
            TotalRevenue = _shift.TotalRevenue,
            ExpectedCash = _shift.ExpectedCash,
            ActualCash = _actualCash,
            DifferenceAmount = _difference,
            DiscrepancyReason = (CbReason.SelectedItem as ComboBoxItem)?.Content?.ToString()
        };
        var (ok, msg) = ReceiptPrintService.PrintShiftZReport(previewShift);
        if (!ok)
        {
            System.Windows.MessageBox.Show(msg, "In Báo cáo Z", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Warning);
        }
    }

    private void BtnCancel_Click(object sender, RoutedEventArgs e) { DialogResult = false; Close(); }
    private void TitleBar_MouseDown(object sender, MouseButtonEventArgs e) { if (e.ChangedButton == MouseButton.Left) DragMove(); }
}
