using System;
using System.Collections.Generic;
using System.Windows;
using SmartSupermarket.POS.Models;
using SmartSupermarket.POS.Services;
using Wpf.Ui.Controls;

namespace SmartSupermarket.POS.Views.Windows;

public partial class ReceiptPreviewWindow : FluentWindow
{
    private readonly string _orderCode;
    private readonly string _customerName;
    private readonly string _cashierName;
    private readonly string _paymentMethod;
    private readonly decimal _subTotal;
    private readonly decimal _vatAmount;
    private readonly decimal _discount;
    private readonly decimal _grandTotal;
    private readonly decimal _changeDue;
    private readonly List<CartItem> _items;

    public ReceiptPreviewWindow(
        string orderCode,
        string customerName,
        string paymentMethod,
        decimal subTotal,
        decimal discount,
        decimal grandTotal,
        decimal changeDue,
        List<CartItem> items,
        string? cashierName = null,
        DateTime? orderTime = null)
    {
        InitializeComponent();

        _orderCode = orderCode;
        _customerName = string.IsNullOrWhiteSpace(customerName) ? "Khách Lẻ" : customerName;
        _cashierName = string.IsNullOrWhiteSpace(cashierName) ? AuthService.CurrentUser.FullName : cashierName;
        _paymentMethod = paymentMethod;
        _subTotal = subTotal;
        _discount = discount;
        _grandTotal = grandTotal;
        _changeDue = changeDue;
        _items = items ?? new List<CartItem>();
        _vatAmount = Math.Round(_subTotal * 0.08m, 0);

        TxtOrderCode.Text = _orderCode;
        TxtOrderTime.Text = (orderTime ?? DateTime.Now).ToString("dd/MM/yyyy HH:mm:ss");
        TxtCashier.Text = _cashierName;
        TxtCustomer.Text = _customerName;
        TxtPaymentMethod.Text = _paymentMethod;

        TxtSubTotal.Text = $"{_subTotal:N0} đ";
        TxtVat.Text = $"{_vatAmount:N0} đ";
        TxtDiscount.Text = $"-{_discount:N0} đ";
        TxtGrandTotal.Text = $"{_grandTotal:N0} đ";
        TxtChangeDue.Text = $"{_changeDue:N0} đ";

        IcReceiptItems.ItemsSource = _items;
    }

    private void TitleBar_MouseDown(object sender, System.Windows.Input.MouseButtonEventArgs e)
    {
        if (e.ChangedButton == System.Windows.Input.MouseButton.Left)
        {
            DragMove();
        }
    }

    private void BtnPrint_Click(object sender, RoutedEventArgs e)
    {
        var (success, message) = ReceiptPrintService.PrintThermalReceipt(
            _orderCode,
            _customerName,
            _cashierName,
            _paymentMethod,
            _subTotal,
            _vatAmount,
            _discount,
            _grandTotal,
            _changeDue,
            _items,
            showDialogIfNoPrinter: true);

        if (success)
        {
            System.Windows.MessageBox.Show(message, "In Hóa Đơn", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Information);
            DialogResult = true;
            Close();
        }
        else
        {
            var retry = System.Windows.MessageBox.Show(
                $"{message}\n\nBạn có muốn thử gửi lại lệnh in không?",
                "Lỗi in hóa đơn",
                System.Windows.MessageBoxButton.YesNo,
                System.Windows.MessageBoxImage.Warning);

            if (retry == System.Windows.MessageBoxResult.Yes)
            {
                BtnPrint_Click(sender, e);
            }
        }
    }

    private void BtnClose_Click(object sender, RoutedEventArgs e)
    {
        Close();
    }
}
