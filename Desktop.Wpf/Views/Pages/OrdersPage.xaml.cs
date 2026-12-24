using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Microsoft.Win32;
using SmartSupermarket.POS.Models;
using SmartSupermarket.POS.Services;
using SmartSupermarket.POS.Views.Windows;

namespace SmartSupermarket.POS.Views.Pages;

public partial class OrdersPage : Page
{
    private readonly ApiService _apiService = new();
    private List<OrderItem> _allOrders = new();
    private string _dateFilter = "ALL"; // ALL | TODAY | WEEK
    private bool _isInitialized = false;

    public OrdersPage()
    {
        InitializeComponent();
        _isInitialized = true;
        Loaded += async (s, e) => await LoadOrdersAsync();
    }

    private async Task LoadOrdersAsync()
    {
        var (success, message, orders) = await _apiService.GetOrdersAsync();
        if (!success)
        {
            MessageBox.Show(message, "Đơn hàng", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        _allOrders = orders;
        ApplyFilter();
    }

    private void ApplyFilter()
    {
        if (!_isInitialized || DgvOrders == null) return;

        string query = TxtSearchOrder?.Text?.Trim().ToLowerInvariant() ?? "";
        string status = (CbStatusFilter?.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "";
        if (status == "Tất cả trạng thái") status = "";

        DateTime today = DateTime.Today;
        DateTime weekAgo = DateTime.Today.AddDays(-7);

        var filtered = _allOrders.Where(o =>
        {
            bool matchQuery = string.IsNullOrEmpty(query) ||
                              o.DisplayOrderCode.ToLowerInvariant().Contains(query) ||
                              o.CustomerName.ToLowerInvariant().Contains(query) ||
                              o.EmployeeName.ToLowerInvariant().Contains(query) ||
                              o.PaymentMethod.ToLowerInvariant().Contains(query);

            bool matchStatus = string.IsNullOrEmpty(status) || o.Status.Contains(status, StringComparison.OrdinalIgnoreCase);

            bool matchDate = _dateFilter switch
            {
                "TODAY" => o.OrderDate.Date == today,
                "WEEK" => o.OrderDate.Date >= weekAgo,
                _ => true
            };

            return matchQuery && matchStatus && matchDate;
        }).ToList();

        DgvOrders.ItemsSource = filtered;
        UpdateSummary(filtered);
    }

    private async void BtnRefresh_Click(object sender, RoutedEventArgs e) => await LoadOrdersAsync();

    private void TxtSearchOrder_TextChanged(object sender, TextChangedEventArgs e)
    {
        if (_isInitialized) ApplyFilter();
    }

    private void CbStatusFilter_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_isInitialized) ApplyFilter();
    }

    private void BtnFilterToday_Click(object sender, RoutedEventArgs e)
    {
        _dateFilter = "TODAY";
        ApplyFilter();
    }

    private void BtnFilterWeek_Click(object sender, RoutedEventArgs e)
    {
        _dateFilter = "WEEK";
        ApplyFilter();
    }

    private void BtnFilterAll_Click(object sender, RoutedEventArgs e)
    {
        _dateFilter = "ALL";
        ApplyFilter();
    }

    private void UpdateSummary(List<OrderItem> list)
    {
        if (TxtOrderCountSummary != null)
            TxtOrderCountSummary.Text = $"Hiển thị: {list.Count} / {_allOrders.Count} đơn hàng";
        if (TxtTotalRevenueSummary != null)
            TxtTotalRevenueSummary.Text = $"Tổng thực thu: {list.Where(x => x.Status != "Đã hủy").Sum(x => x.FinalAmount):N0} đ";
    }

    private void BtnViewDetail_Click(object sender, RoutedEventArgs e) => _ = ShowSelectedOrderReceiptAsync();
    private void BtnPrintReceipt_Click(object sender, RoutedEventArgs e) => _ = ShowSelectedOrderReceiptAsync();
    private void DgvOrders_MouseDoubleClick(object sender, MouseButtonEventArgs e) => _ = ShowSelectedOrderReceiptAsync();

    private async Task ShowSelectedOrderReceiptAsync()
    {
        if (DgvOrders.SelectedItem is not OrderItem order)
        {
            MessageBox.Show("Vui lòng chọn một đơn hàng từ bảng để xem chi tiết / in hóa đơn.",
                            "Chưa chọn đơn hàng", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        if (!order.Items.Any())
        {
            var detailRes = await _apiService.GetOrderByIdAsync(order.OrderId);
            if (detailRes.Success && detailRes.Order != null && detailRes.Order.Items.Any())
                order.Items = detailRes.Order.Items;
        }

        var cartItems = order.Items.Any()
            ? order.Items
            : new List<CartItem>
            {
                new() { ProductName = "Sản phẩm theo đơn " + order.DisplayOrderCode, Quantity = 1, UnitPrice = order.FinalAmount }
            };

        var receiptWin = new ReceiptPreviewWindow(
            order.DisplayOrderCode,
            order.CustomerName,
            order.PaymentMethod,
            order.TotalAmount > 0 ? order.TotalAmount : order.FinalAmount,
            order.DiscountAmount,
            order.FinalAmount,
            0,
            cartItems,
            order.EmployeeName,
            order.OrderDate)
        {
            Owner = Window.GetWindow(this)
        };
        receiptWin.ShowDialog();
    }

    private void BtnExportExcel_Click(object sender, RoutedEventArgs e)
    {
        var items = DgvOrders.ItemsSource as List<OrderItem> ?? _allOrders;
        if (!items.Any())
        {
            MessageBox.Show("Không có dữ liệu đơn hàng để xuất file.", "Thông báo", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        var saveDialog = new SaveFileDialog
        {
            Filter = "CSV File (*.csv)|*.csv",
            FileName = $"BaoCao_DonHang_{DateTime.Now:yyyyMMdd_HHmm}.csv"
        };

        if (saveDialog.ShowDialog() == true)
        {
            try
            {
                var sb = new StringBuilder();
                sb.AppendLine("Mã Đơn,Khách Hàng,Thu Ngân,Thời Gian,Phương Thức,Tổng Tiền,Trạng Thái");
                foreach (var o in items)
                {
                    sb.AppendLine($"\"{o.DisplayOrderCode}\",\"{o.CustomerName}\",\"{o.EmployeeName}\",\"{o.FormattedDate}\",\"{o.PaymentMethod}\",\"{o.FinalAmount}\",\"{o.Status}\"");
                }
                File.WriteAllText(saveDialog.FileName, sb.ToString(), new UTF8Encoding(true));
                MessageBox.Show($"Đã xuất thành công {items.Count} đơn hàng ra file CSV:\n{saveDialog.FileName}", "Xuất CSV thành công", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi khi xuất file: {ex.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }

    private async void BtnCancelOrder_Click(object sender, RoutedEventArgs e)
    {
        if (DgvOrders.SelectedItem is not OrderItem order)
        {
            MessageBox.Show("Vui lòng chọn đơn hàng cần hủy.", "Thông báo", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        if (order.Status == "Đã hủy")
        {
            MessageBox.Show("Đơn hàng này đã ở trạng thái Đã hủy trước đó.", "Thông báo", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        string reason = "Hủy đơn theo yêu cầu tại quầy";
        string? managerPin = null;
        string? note = null;

        var role = AuthService.CurrentUser.Role ?? "Staff";
        if (!role.Equals("Admin", StringComparison.OrdinalIgnoreCase) &&
            !role.Equals("Manager", StringComparison.OrdinalIgnoreCase))
        {
            var dlg = new ManagerApprovalDialog(
                $"Hủy đơn hàng {order.DisplayOrderCode}",
                $"Khách: {order.CustomerName} • Giá trị: {order.FormattedFinalAmount}")
            {
                Owner = Window.GetWindow(this)
            };

            if (dlg.ShowDialog() != true || !dlg.IsApproved)
                return;

            reason = dlg.SelectedReason;
            managerPin = dlg.ManagerPin;
            note = dlg.Note;
        }
        else
        {
            var confirm = MessageBox.Show($"Bạn có chắc chắn muốn hủy đơn hàng {order.DisplayOrderCode} không?",
                                          "Xác nhận hủy đơn", MessageBoxButton.YesNo, MessageBoxImage.Question);
            if (confirm != MessageBoxResult.Yes) return;
        }

        var (success, message) = await _apiService.CancelOrderAsync(order.OrderId, reason, managerPin, note);
        if (!success)
        {
            MessageBox.Show($"Không thể hủy đơn hàng:\n{message}", "Lỗi hủy đơn", MessageBoxButton.OK, MessageBoxImage.Error);
            return;
        }

        await LoadOrdersAsync();
        MessageBox.Show(message, "Hủy đơn thành công", MessageBoxButton.OK, MessageBoxImage.Information);
    }
}
