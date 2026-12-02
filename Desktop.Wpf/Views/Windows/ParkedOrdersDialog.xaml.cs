using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using SmartSupermarket.POS.Models;
using SmartSupermarket.POS.Services;
using Wpf.Ui.Controls;

namespace SmartSupermarket.POS.Views.Windows;

public partial class ParkedOrdersDialog : FluentWindow
{
    public ParkedOrder? SelectedOrderToResume { get; private set; }

    public ParkedOrdersDialog()
    {
        InitializeComponent();
        RefreshList();
    }

    private void RefreshList()
    {
        var list = PosSessionState.ParkedOrders.ToList();
        DgvParkedOrders.ItemsSource = list;
        TxtCount.Text = $" ({list.Count})";

        BtnResume.IsEnabled = list.Count > 0;
        BtnDelete.IsEnabled = list.Count > 0;

        if (list.Count > 0)
        {
            DgvParkedOrders.SelectedIndex = 0;
        }
        else
        {
            DgvDetails.ItemsSource = null;
            TxtOrderMeta.Text = "Hiện chưa có đơn tạm nào đang lưu.";
        }
    }

    private void DgvParkedOrders_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (DgvParkedOrders.SelectedItem is ParkedOrder order)
        {
            DgvDetails.ItemsSource = order.Items.ToList();
            string promoText = string.IsNullOrWhiteSpace(order.AppliedPromoCode) ? "Không" : $"{order.AppliedPromoCode} (-{order.DiscountAmount:N0} đ)";
            string payText = order.PaymentMethod == 2 ? "VietQR" : (order.PaymentMethod == 3 ? "Thẻ POS" : "Tiền mặt");
            TxtOrderMeta.Text = $"Khách: {order.CustomerName} • Voucher: {promoText} • Thanh toán: {payText}";
        }
    }

    private void BtnResume_Click(object sender, RoutedEventArgs e)
    {
        if (DgvParkedOrders.SelectedItem is not ParkedOrder order) return;

        if (PosSessionState.CartItems.Any())
        {
            var confirm = System.Windows.MessageBox.Show(
                "Giỏ hàng hiện tại đang có sản phẩm.\nChọn YES để tạm giữ giỏ hiện tại rồi nạp đơn này, hoặc NO để hủy thao tác.",
                "Giỏ hàng đang mở",
                System.Windows.MessageBoxButton.YesNo,
                System.Windows.MessageBoxImage.Question);

            if (confirm != System.Windows.MessageBoxResult.Yes) return;

            PosSessionState.ParkedOrders.Add(new ParkedOrder
            {
                ParkId = $"TAM-{System.DateTime.Now:HHmmss}",
                ParkedAt = System.DateTime.Now,
                CustomerId = PosSessionState.CurrentCustomerId,
                CustomerName = PosSessionState.CustomerName,
                CustomerPhone = PosSessionState.CustomerPhone,
                CustomerTier = PosSessionState.CustomerTier,
                LoyaltyPoints = PosSessionState.CustomerLoyaltyPoints,
                AppliedPromoCode = PosSessionState.AppliedPromoCode,
                DiscountAmount = PosSessionState.DiscountAmount,
                PaymentMethod = PosSessionState.SelectedPaymentMethod,
                Items = PosSessionState.CartItems.Select(i => new CartItem
                {
                    ProductId = i.ProductId,
                    ProductName = i.ProductName,
                    Barcode = i.Barcode,
                    CategoryId = i.CategoryId,
                    UnitPrice = i.UnitPrice,
                    Quantity = i.Quantity,
                    DiscountPercent = i.DiscountPercent
                }).ToList()
            });
        }

        SelectedOrderToResume = order;
        PosSessionState.ParkedOrders.Remove(order);
        DialogResult = true;
        Close();
    }

    private void BtnDelete_Click(object sender, RoutedEventArgs e)
    {
        if (DgvParkedOrders.SelectedItem is not ParkedOrder order) return;

        var confirm = System.Windows.MessageBox.Show(
            $"Xác nhận xóa đơn tạm [{order.ParkId}]?",
            "Xóa đơn tạm",
            System.Windows.MessageBoxButton.YesNo,
            System.Windows.MessageBoxImage.Question);

        if (confirm == System.Windows.MessageBoxResult.Yes)
        {
            PosSessionState.ParkedOrders.Remove(order);
            RefreshList();
            PosSessionState.NotifyStateChanged();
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
