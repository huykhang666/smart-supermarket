using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using SmartSupermarket.POS.Models;
using SmartSupermarket.POS.Services;
using Wpf.Ui.Controls;

namespace SmartSupermarket.POS.Views.Windows;

public partial class PosReturnDialog : FluentWindow
{
    public class ReturnRowItem
    {
        public int ProductId { get; set; }
        public string ProductName { get; set; } = string.Empty;
        public string Barcode { get; set; } = string.Empty;
        public decimal UnitPrice { get; set; }
        public int OriginalQty { get; set; }
        public int ReturnQty { get; set; }
        public decimal RefundSubTotal => UnitPrice * ReturnQty;
        public string FormattedUnitPrice => $"{UnitPrice:N0} đ";
        public string FormattedRefundSubTotal => $"{RefundSubTotal:N0} đ";
    }

    private readonly ApiService _apiService = new();
    private readonly List<ReturnRowItem> _rows = new();
    private OrderItem? _loadedOrder;
    private bool _isSubmitting = false;

    public PosReturnDialog()
    {
        InitializeComponent();
        TxtOrderCode.Focus();
    }

    private async void BtnSearchOrder_Click(object sender, RoutedEventArgs e) => await SearchOrderAsync();

    private async void TxtOrderCode_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
        {
            await SearchOrderAsync();
            e.Handled = true;
        }
    }

    private async Task SearchOrderAsync()
    {
        string raw = (TxtOrderCode.Text ?? "").Trim().ToUpperInvariant();
        if (string.IsNullOrWhiteSpace(raw))
        {
            TxtOrderStatus.Text = "Vui lòng nhập mã hóa đơn cần tìm.";
            TxtOrderStatus.Foreground = (Brush)FindResource("WarningBrush");
            return;
        }

        string numeric = new string(raw.Where(char.IsDigit).ToArray());
        if (!int.TryParse(numeric, out int orderId) || orderId <= 0)
        {
            TxtOrderStatus.Text = "Mã hóa đơn không hợp lệ (ví dụ: ORD-00012 hoặc 12).";
            TxtOrderStatus.Foreground = (Brush)FindResource("DangerBrush");
            return;
        }

        BtnSearchOrder.IsEnabled = false;
        TxtOrderStatus.Text = "Đang tra cứu hóa đơn từ máy chủ...";
        TxtOrderStatus.Foreground = (Brush)FindResource("Primary600Brush");

        try
        {
            var (success, message, order) = await _apiService.GetOrderByIdAsync(orderId);
            if (!success || order == null)
            {
                _loadedOrder = null;
                _rows.Clear();
                DgvItems.ItemsSource = null;
                TxtOrderSummary.Text = "Không tìm thấy hóa đơn";
                TxtOrderStatus.Text = message;
                TxtOrderStatus.Foreground = (Brush)FindResource("DangerBrush");
                UpdateTotalRefund();
                return;
            }

            _loadedOrder = order;
            _rows.Clear();
            foreach (var item in order.Items)
            {
                _rows.Add(new ReturnRowItem
                {
                    ProductId = item.ProductId,
                    ProductName = item.ProductName,
                    Barcode = item.Barcode,
                    UnitPrice = item.UnitPrice,
                    OriginalQty = item.Quantity,
                    ReturnQty = 0
                });
            }

            DgvItems.ItemsSource = null;
            DgvItems.ItemsSource = _rows;
            TxtOrderSummary.Text = $"{order.DisplayOrderCode} • {order.CustomerName} • {order.FormattedFinalAmount}";
            TxtOrderStatus.Text = $"Ngày: {order.FormattedDate} • Trạng thái: {order.Status}";
            TxtOrderStatus.Foreground = (Brush)FindResource("SuccessBrush");
            UpdateTotalRefund();
        }
        finally
        {
            BtnSearchOrder.IsEnabled = true;
        }
    }

    private void BtnIncReturn_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement el && el.Tag is ReturnRowItem row)
        {
            if (row.ReturnQty < row.OriginalQty)
            {
                row.ReturnQty++;
                DgvItems.Items.Refresh();
                UpdateTotalRefund();
            }
        }
    }

    private void BtnDecReturn_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement el && el.Tag is ReturnRowItem row)
        {
            if (row.ReturnQty > 0)
            {
                row.ReturnQty--;
                DgvItems.Items.Refresh();
                UpdateTotalRefund();
            }
        }
    }

    private void UpdateTotalRefund()
    {
        decimal total = _rows.Sum(r => r.RefundSubTotal);
        TxtTotalRefund.Text = $"{total:N0} đ";
        BtnConfirmRefund.IsEnabled = !_isSubmitting && _loadedOrder != null && _rows.Any(r => r.ReturnQty > 0);
    }

    private async void BtnConfirmRefund_Click(object sender, RoutedEventArgs e)
    {
        if (_isSubmitting || _loadedOrder == null) return;
        var selectedItems = _rows.Where(r => r.ReturnQty > 0).ToList();
        if (!selectedItems.Any()) return;

        string reason = TxtReason.Text?.Trim() ?? "Khách đổi trả hàng tại quầy";
        if (string.IsNullOrWhiteSpace(reason)) reason = "Khách đổi trả hàng tại quầy";

        decimal totalRefund = selectedItems.Sum(r => r.RefundSubTotal);
        var confirm = System.Windows.MessageBox.Show(
            $"Xác nhận hoàn trả {selectedItems.Sum(x => x.ReturnQty)} sản phẩm từ đơn {_loadedOrder.DisplayOrderCode}?\nTổng tiền hoàn: {totalRefund:N0} đ",
            "Xác nhận đổi/trả hàng",
            System.Windows.MessageBoxButton.YesNo,
            System.Windows.MessageBoxImage.Question);

        if (confirm != System.Windows.MessageBoxResult.Yes) return;

        _isSubmitting = true;
        BtnConfirmRefund.IsEnabled = false;
        BtnConfirmRefund.Content = "Đang xử lý hoàn trả...";
        TxtActionMessage.Text = "Đang gửi yêu cầu hoàn trả & nhập kho...";
        TxtActionMessage.Foreground = (Brush)FindResource("Primary600Brush");

        try
        {
            var payloadItems = selectedItems.Select(x => (x.ProductId, x.ReturnQty)).ToList();
            var (success, message, _) = await _apiService.RefundOrderAsync(
                _loadedOrder.OrderId,
                AuthService.CurrentUser.UserId,
                reason,
                payloadItems);

            if (!success)
            {
                TxtActionMessage.Text = message;
                TxtActionMessage.Foreground = (Brush)FindResource("DangerBrush");
                System.Windows.MessageBox.Show(message, "Lỗi hoàn trả", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Error);
                return;
            }

            TxtActionMessage.Text = message;
            TxtActionMessage.Foreground = (Brush)FindResource("SuccessBrush");

            // Show/print refund receipt
            var refundCart = selectedItems.Select(x => new CartItem
            {
                ProductId = x.ProductId,
                ProductName = $"[TRẢ] {x.ProductName}",
                Barcode = x.Barcode,
                UnitPrice = x.UnitPrice,
                Quantity = x.ReturnQty
            }).ToList();

            var receipt = new ReceiptPreviewWindow(
                $"RTN-{_loadedOrder.OrderId:D5}",
                _loadedOrder.CustomerName,
                "Hoàn tiền mặt",
                totalRefund,
                0,
                totalRefund,
                0,
                refundCart)
            {
                Owner = this
            };
            receipt.ShowDialog();

            DialogResult = true;
            Close();
        }
        finally
        {
            _isSubmitting = false;
            BtnConfirmRefund.Content = "Xác nhận hoàn tiền & nhập kho";
            UpdateTotalRefund();
        }
    }

    private void BtnClose_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }

    private void TitleBar_MouseDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ChangedButton == MouseButton.Left) DragMove();
    }
}
