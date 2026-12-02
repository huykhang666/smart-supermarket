using System;
using System.Collections.Generic;
using System.Linq;
using System.Media;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using SmartSupermarket.POS.Models;
using SmartSupermarket.POS.Services;
using SmartSupermarket.POS.Views.Windows;

namespace SmartSupermarket.POS.Views.Pages;

public partial class PosPage : Page
{
    private readonly ApiService _apiService = new();
    private List<ProductItem> _allProducts = new();
    private string _currentCategory = "";
    private bool _isInitialized = false;
    private bool _isProcessingCheckout = false;
    private OrderItem? _lastCompletedOrder;

    public PosPage()
    {
        InitializeComponent();
        _isInitialized = true;
        DgCart.ItemsSource = PosSessionState.CartItems;
        RestoreUiFromSessionState();

        Loaded += async (s, e) =>
        {
            await LoadProductsAsync();
            RestoreUiFromSessionState();
            TxtSearch.Focus();
        };
    }

    private void RestoreUiFromSessionState()
    {
        if (TxtCustomerPhone != null && TxtCustomerPhone.Text != PosSessionState.CustomerPhone)
            TxtCustomerPhone.Text = PosSessionState.CustomerPhone;

        if (TxtVoucherCode != null && TxtVoucherCode.Text != PosSessionState.AppliedPromoCode)
            TxtVoucherCode.Text = PosSessionState.AppliedPromoCode;

        UpdateCustomerBadgeVisual();
        UpdateParkedBadge();
        DgCart.Items.Refresh();
        UpdateBilling();
    }

    private async Task LoadProductsAsync()
    {
        _allProducts = await _apiService.GetProductsAsync();
        ApplyFilter();
    }

    private void ApplyFilter()
    {
        if (!_isInitialized || IcProducts == null) return;

        string query = TxtSearch?.Text?.Trim().ToLowerInvariant() ?? "";
        string cat = (CbCategoryFilter?.SelectedItem as ComboBoxItem)?.Tag?.ToString() ?? _currentCategory;
        if (cat == "ALL") cat = "";

        var filtered = _allProducts.Where(p =>
        {
            bool matchCategory = string.IsNullOrEmpty(cat) || p.CategoryName.Contains(cat, StringComparison.OrdinalIgnoreCase);
            bool matchQuery = string.IsNullOrEmpty(query) ||
                              p.ProductName.ToLowerInvariant().Contains(query) ||
                              p.Barcode.Contains(query);
            return matchCategory && matchQuery;
        }).ToList();

        IcProducts.ItemsSource = filtered;

        if (TxtProductCount != null)
        {
            TxtProductCount.Text = $"{filtered.Count} sản phẩm";
        }
    }

    private void TxtSearch_TextChanged(object sender, TextChangedEventArgs e)
    {
        if (_isInitialized) ApplyFilter();
    }

    private async void TxtSearch_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter) return;
        e.Handled = true;

        string code = TxtSearch.Text?.Trim() ?? "";
        if (string.IsNullOrEmpty(code)) return;

        var matched = _allProducts.FirstOrDefault(p => string.Equals(p.Barcode, code, StringComparison.OrdinalIgnoreCase));
        if (matched == null)
        {
            matched = await _apiService.GetProductByBarcodeAsync(code);
        }

        if (matched == null)
        {
            // If only 1 item matches name/barcode filter, add it; otherwise alert not found
            var candidates = _allProducts.Where(p =>
                p.Barcode.Equals(code, StringComparison.OrdinalIgnoreCase) ||
                p.ProductName.Contains(code, StringComparison.OrdinalIgnoreCase)).ToList();

            if (candidates.Count == 1)
                matched = candidates[0];
        }

        if (matched != null)
        {
            AddToCart(matched);
            if (AppSettingsService.Current.BeepOnScan)
            {
                try { SystemSounds.Beep.Play(); } catch { }
            }
            TxtSearch.Clear();
            TxtSearch.Focus();
        }
        else
        {
            MessageBox.Show($"Không tìm thấy sản phẩm có mã vạch \"{code}\".", "Quét mã vạch", MessageBoxButton.OK, MessageBoxImage.Warning);
            TxtSearch.SelectAll();
            TxtSearch.Focus();
        }
    }

    private void CbCategoryFilter_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!_isInitialized) return;
        var tag = (CbCategoryFilter.SelectedItem as ComboBoxItem)?.Tag?.ToString() ?? "";
        _currentCategory = tag == "ALL" ? "" : tag;
        ApplyFilter();
    }

    private void ProductCard_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement el && el.Tag is ProductItem prod)
        {
            AddToCart(prod);
            TxtSearch.Focus();
        }
    }

    private void AddToCart(ProductItem prod)
    {
        var existing = PosSessionState.CartItems.FirstOrDefault(c => c.ProductId == prod.ProductId);
        if (existing != null)
        {
            existing.Quantity++;
            DgCart.Items.Refresh();
        }
        else
        {
            PosSessionState.CartItems.Add(new CartItem
            {
                ProductId = prod.ProductId,
                ProductName = prod.ProductName,
                Barcode = prod.Barcode,
                CategoryId = prod.CategoryId,
                UnitPrice = prod.Price,
                Quantity = 1
            });
        }
        UpdateBilling();
    }

    private void BtnIncQty_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement el && el.Tag is CartItem item)
        {
            item.Quantity++;
            DgCart.Items.Refresh();
            UpdateBilling();
        }
    }

    private void BtnDecQty_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement el && el.Tag is CartItem item)
        {
            if (item.Quantity > 1)
            {
                item.Quantity--;
                DgCart.Items.Refresh();
                UpdateBilling();
            }
            else
            {
                RemoveCartItemWithPermission(item);
            }
        }
    }

    private void BtnRemoveItem_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement el && el.Tag is CartItem item)
        {
            RemoveCartItemWithPermission(item);
        }
    }

    private static bool RequiresManagerPin()
    {
        var role = AuthService.CurrentUser.Role ?? "Staff";
        return !role.Equals("Admin", StringComparison.OrdinalIgnoreCase) &&
               !role.Equals("Manager", StringComparison.OrdinalIgnoreCase);
    }

    private void RemoveCartItemWithPermission(CartItem item)
    {
        if (RequiresManagerPin())
        {
            var dlg = new ManagerApprovalDialog(
                "Xóa mặt hàng khỏi giỏ",
                $"Mặt hàng: {item.ProductName} (SL: {item.Quantity}, Thành tiền: {item.FormattedTotal})")
            {
                Owner = Window.GetWindow(this)
            };

            if (dlg.ShowDialog() != true || !dlg.IsApproved)
                return;
        }

        PosSessionState.CartItems.Remove(item);
        UpdateBilling();
    }

    private void BtnClearCart_Click(object sender, RoutedEventArgs e)
    {
        if (!PosSessionState.CartItems.Any()) return;

        if (RequiresManagerPin())
        {
            decimal total = PosSessionState.CartItems.Sum(x => x.TotalAmount);
            var dlg = new ManagerApprovalDialog(
                "Hủy toàn bộ giỏ hàng",
                $"Giỏ hàng hiện có {PosSessionState.CartItems.Sum(x => x.Quantity)} sản phẩm • Tổng tạm tính: {total:N0} đ")
            {
                Owner = Window.GetWindow(this)
            };

            if (dlg.ShowDialog() != true || !dlg.IsApproved)
                return;
        }
        else
        {
            var res = MessageBox.Show("Bạn có chắc chắn muốn xóa toàn bộ giỏ hàng?", "Xóa Giỏ Hàng", MessageBoxButton.YesNo, MessageBoxImage.Question);
            if (res != MessageBoxResult.Yes) return;
        }

        PosSessionState.ResetCartAndCustomer();
        RestoreUiFromSessionState();
    }

    private void UpdateBilling()
    {
        var (subTotal, discount, grandTotal) = ComputeTotals();

        if (TxtSubTotal != null) TxtSubTotal.Text = $"{subTotal:N0} đ";
        if (TxtDiscount != null) TxtDiscount.Text = $"-{discount:N0} đ";
        if (TxtGrandTotal != null) TxtGrandTotal.Text = $"{grandTotal:N0} đ";
        if (TxtCartItemCount != null) TxtCartItemCount.Text = $"({PosSessionState.CartItems.Sum(x => x.Quantity)})";
        if (PnlCartEmpty != null) PnlCartEmpty.Visibility = PosSessionState.CartItems.Any() ? Visibility.Collapsed : Visibility.Visible;
    }

    private async void BtnApplyVoucher_Click(object sender, RoutedEventArgs e)
    {
        string code = TxtVoucherCode.Text?.Trim().ToUpperInvariant() ?? "";
        if (string.IsNullOrEmpty(code))
        {
            PosSessionState.AppliedPromoCode = string.Empty;
            PosSessionState.AppliedPromoName = string.Empty;
            PosSessionState.DiscountAmount = 0;
            UpdateBilling();
            return;
        }

        if (!PosSessionState.CartItems.Any())
        {
            MessageBox.Show("Vui lòng thêm sản phẩm vào giỏ trước khi áp dụng mã khuyến mãi.", "Giỏ hàng trống", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        BtnApplyVoucher.IsEnabled = false;
        BtnApplyVoucher.Content = "Đang kiểm...";

        try
        {
            decimal subTotal = PosSessionState.CartItems.Sum(x => x.TotalAmount);
            var res = await _apiService.ApplyPromotionAsync(code, subTotal, PosSessionState.CartItems.ToList());
            if (res.IsSuccess)
            {
                PosSessionState.AppliedPromoCode = res.PromotionCode;
                PosSessionState.AppliedPromoName = res.PromotionName;
                PosSessionState.DiscountAmount = res.DiscountAmount;
                UpdateBilling();
                MessageBox.Show(
                    $"Áp dụng khuyến mãi [{res.PromotionCode}] thành công!\n{res.PromotionName}\nSố tiền giảm: {res.DiscountAmount:N0} đ",
                    "Khuyến Mãi Hợp Lệ",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);
            }
            else
            {
                MessageBox.Show(res.Message, "Không đủ điều kiện áp dụng", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }
        finally
        {
            BtnApplyVoucher.IsEnabled = true;
            BtnApplyVoucher.Content = "Áp dụng";
        }
    }

    private void BtnPickPromotion_Click(object sender, RoutedEventArgs e)
    {
        decimal subTotal = PosSessionState.CartItems.Sum(x => x.TotalAmount);
        var dlg = new PromotionSelectDialog(subTotal, PosSessionState.CartItems.ToList())
        {
            Owner = Window.GetWindow(this)
        };

        if (dlg.ShowDialog() == true && dlg.AppliedResult != null)
        {
            PosSessionState.AppliedPromoCode = dlg.AppliedResult.PromotionCode;
            PosSessionState.AppliedPromoName = dlg.AppliedResult.PromotionName;
            PosSessionState.DiscountAmount = dlg.AppliedResult.DiscountAmount;
            TxtVoucherCode.Text = PosSessionState.AppliedPromoCode;
            UpdateBilling();
        }
    }

    private async void TxtCustomerPhone_TextChanged(object sender, TextChangedEventArgs e)
    {
        if (!_isInitialized || TxtCustomerPhone == null || TxtCustomerLoyaltyInfo == null) return;

        string phone = TxtCustomerPhone.Text?.Trim() ?? "";
        PosSessionState.CustomerPhone = phone;

        if (phone.Length >= 9)
        {
            var customer = await _apiService.LookupCustomerAsync(phone);
            if (customer != null)
            {
                PosSessionState.CurrentCustomerId = customer.CustomerId;
                PosSessionState.CustomerName = customer.FullName;
                PosSessionState.CustomerTier = customer.Tier;
                PosSessionState.CustomerLoyaltyPoints = customer.LoyaltyPoints;
                UpdateCustomerBadgeVisual();
                return;
            }
        }

        PosSessionState.CurrentCustomerId = null;
        PosSessionState.CustomerName = "Khách Lẻ";
        PosSessionState.CustomerTier = string.Empty;
        PosSessionState.CustomerLoyaltyPoints = 0;
        UpdateCustomerBadgeVisual();
    }

    private void UpdateCustomerBadgeVisual()
    {
        if (TxtCustomerLoyaltyInfo == null) return;

        if (PosSessionState.CurrentCustomerId.HasValue)
        {
            TxtCustomerLoyaltyInfo.Text = $"{PosSessionState.CustomerTier}: {PosSessionState.CustomerName} • {PosSessionState.CustomerLoyaltyPoints}đ";
            TxtCustomerLoyaltyInfo.Foreground = new SolidColorBrush(Color.FromRgb(2, 132, 199));
            if (BorderCustomerBadge != null)
            {
                BorderCustomerBadge.Background = new SolidColorBrush(Color.FromRgb(240, 249, 255));
                BorderCustomerBadge.BorderBrush = new SolidColorBrush(Color.FromRgb(186, 230, 253));
            }
            if (IconCustomerBadge != null)
            {
                IconCustomerBadge.Symbol = Wpf.Ui.Controls.SymbolRegular.PersonStar20;
                IconCustomerBadge.Foreground = new SolidColorBrush(Color.FromRgb(2, 132, 199));
            }
        }
        else
        {
            TxtCustomerLoyaltyInfo.Text = "Khách Lẻ";
            TxtCustomerLoyaltyInfo.Foreground = new SolidColorBrush(Color.FromRgb(51, 65, 85));
            if (BorderCustomerBadge != null)
            {
                BorderCustomerBadge.Background = new SolidColorBrush(Color.FromRgb(255, 255, 255));
                BorderCustomerBadge.BorderBrush = new SolidColorBrush(Color.FromRgb(203, 213, 225));
            }
            if (IconCustomerBadge != null)
            {
                IconCustomerBadge.Symbol = Wpf.Ui.Controls.SymbolRegular.Person20;
                IconCustomerBadge.Foreground = new SolidColorBrush(Color.FromRgb(100, 116, 139));
            }
        }
    }

    private void UpdateParkedBadge()
    {
        if (TxtParkedCount != null)
            TxtParkedCount.Text = $"Đơn tạm ({PosSessionState.ParkedOrders.Count})";
    }

    private void BtnParkOrder_Click(object sender, RoutedEventArgs e)
    {
        if (!PosSessionState.CartItems.Any())
        {
            MessageBox.Show("Giỏ hàng đang trống, không thể lưu đơn tạm!", "Thông Báo", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        var parked = new ParkedOrder
        {
            ParkId = $"TAM-{DateTime.Now:HHmmss}",
            ParkedAt = DateTime.Now,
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
        };

        PosSessionState.ParkedOrders.Add(parked);
        PosSessionState.ResetCartAndCustomer();
        RestoreUiFromSessionState();
        MessageBox.Show($"Đã lưu đơn tạm [{parked.ParkId}] thành công!", "Lưu Đơn Tạm", MessageBoxButton.OK, MessageBoxImage.Information);
    }

    private void BtnResumeParked_Click(object sender, RoutedEventArgs e)
    {
        if (!PosSessionState.ParkedOrders.Any())
        {
            MessageBox.Show("Không có đơn hàng tạm nào đang chờ!", "Thông Báo", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        var dlg = new ParkedOrdersDialog
        {
            Owner = Window.GetWindow(this)
        };

        if (dlg.ShowDialog() == true && dlg.SelectedOrderToResume != null)
        {
            var resume = dlg.SelectedOrderToResume;
            PosSessionState.CartItems.Clear();
            foreach (var item in resume.Items)
                PosSessionState.CartItems.Add(item);

            PosSessionState.CurrentCustomerId = resume.CustomerId;
            PosSessionState.CustomerName = resume.CustomerName;
            PosSessionState.CustomerPhone = resume.CustomerPhone;
            PosSessionState.CustomerTier = resume.CustomerTier;
            PosSessionState.CustomerLoyaltyPoints = resume.LoyaltyPoints;
            PosSessionState.AppliedPromoCode = resume.AppliedPromoCode;
            PosSessionState.DiscountAmount = resume.DiscountAmount;
            PosSessionState.SelectedPaymentMethod = resume.PaymentMethod;

            RestoreUiFromSessionState();
        }
        else
        {
            UpdateParkedBadge();
        }
    }

    private void BtnReturnOrder_Click(object sender, RoutedEventArgs e)
    {
        var dlg = new PosReturnDialog
        {
            Owner = Window.GetWindow(this)
        };
        dlg.ShowDialog();
    }

    private void BtnPayCash_Click(object sender, RoutedEventArgs e)
    {
        if (_isProcessingCheckout) return;
        if (!PosSessionState.CartItems.Any())
        {
            MessageBox.Show("Giỏ hàng đang trống, vui lòng chọn sản phẩm!", "Thông Báo", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        PosSessionState.SelectedPaymentMethod = 1;
        var (subTotal, discount, grandTotal) = ComputeTotals();

        var cashDialog = new CashPaymentDialog(grandTotal)
        {
            Owner = Window.GetWindow(this)
        };
        if (cashDialog.ShowDialog() == true)
        {
            _ = CompleteCheckoutAsync("Tiền mặt", 1, subTotal, discount, grandTotal, cashDialog.ChangeDue);
        }
    }

    private void BtnPayQr_Click(object sender, RoutedEventArgs e)
    {
        if (_isProcessingCheckout) return;
        if (!PosSessionState.CartItems.Any())
        {
            MessageBox.Show("Giỏ hàng đang trống, vui lòng chọn sản phẩm!", "Thông Báo", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        var config = AppSettingsService.Current;
        if (config.VietQrBankBin?.Length != 6 || !config.VietQrBankBin.All(char.IsAsciiDigit)
            || string.IsNullOrWhiteSpace(config.VietQrAccountNo) || config.VietQrAccountNo == "0987654321"
            || !config.VietQrAccountNo.All(char.IsAsciiDigit) || string.IsNullOrWhiteSpace(config.VietQrAccountName))
        {
            MessageBox.Show("Vui lòng thiết lập tài khoản nhận VietQR trong Cài đặt.", "VietQR",
                MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        PosSessionState.SelectedPaymentMethod = 2;
        var (subTotal, discount, grandTotal) = ComputeTotals();

        var qrDialog = new QrPaymentWindow(grandTotal, $"S{AuthService.CurrentUser.UserId}")
        {
            Owner = Window.GetWindow(this)
        };
        if (qrDialog.ShowDialog() == true)
        {
            _ = CompleteCheckoutAsync("VietQR", 2, subTotal, discount, grandTotal, 0);
        }
    }

    private void BtnPayCard_Click(object sender, RoutedEventArgs e)
    {
        if (_isProcessingCheckout) return;
        if (!PosSessionState.CartItems.Any())
        {
            MessageBox.Show("Giỏ hàng đang trống, vui lòng chọn sản phẩm!", "Thông Báo", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        PosSessionState.SelectedPaymentMethod = 3;
        var (subTotal, discount, grandTotal) = ComputeTotals();

        var confirm = MessageBox.Show(
            $"Vui lòng quẹt / chạm thẻ trên máy POS ngân hàng.\n\nSố tiền thanh toán: {grandTotal:N0} đ\n\nMáy POS đã xác nhận giao dịch thành công?",
            "Thanh toán Thẻ POS",
            MessageBoxButton.YesNo,
            MessageBoxImage.Question);

        if (confirm == MessageBoxResult.Yes)
        {
            _ = CompleteCheckoutAsync("Thẻ POS", 3, subTotal, discount, grandTotal, 0);
        }
    }

    private (decimal SubTotal, decimal Discount, decimal GrandTotal) ComputeTotals()
    {
        decimal subTotal = PosSessionState.CartItems.Sum(x => x.TotalAmount);
        decimal discount = Math.Min(PosSessionState.DiscountAmount, subTotal);
        decimal grandTotal = Math.Max(0, subTotal - discount);
        return (subTotal, discount, grandTotal);
    }

    private void SetCheckoutBusy(bool busy)
    {
        _isProcessingCheckout = busy;
        BtnPayQr.IsEnabled = !busy;
        BtnPayCash.IsEnabled = !busy;
        BtnPayCard.IsEnabled = !busy;
    }

    private async Task CompleteCheckoutAsync(string paymentMethodLabel, int payMethodCode, decimal subTotal, decimal discount, decimal grandTotal, decimal changeDue)
    {
        if (_isProcessingCheckout) return;
        SetCheckoutBusy(true);

        try
        {
            var snapshotItems = PosSessionState.CartItems.Select(i => new CartItem
            {
                ProductId = i.ProductId,
                ProductName = i.ProductName,
                Barcode = i.Barcode,
                CategoryId = i.CategoryId,
                UnitPrice = i.UnitPrice,
                Quantity = i.Quantity,
                DiscountPercent = i.DiscountPercent
            }).ToList();

            string customerNameSnapshot = PosSessionState.CustomerName;

            var (success, message, createdOrder) = await _apiService.CreateOrderAsync(
                AuthService.CurrentUser.UserId,
                PosSessionState.CurrentCustomerId,
                PosSessionState.CurrentShift?.SessionId,
                PosSessionState.AppliedPromoCode,
                grandTotal,
                payMethodCode,
                snapshotItems);

            if (!success)
            {
                MessageBox.Show(
                    $"Tạo đơn hàng thất bại:\n{message}\n\nGiỏ hàng và thông tin khách hàng vẫn được giữ nguyên.",
                    "Lỗi thanh toán",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
                return;
            }

            if (createdOrder is null || createdOrder.OrderId <= 0 || string.IsNullOrWhiteSpace(createdOrder.OrderCode))
            {
                MessageBox.Show("Máy chủ đã nhận yêu cầu nhưng thiếu mã đơn. Kiểm tra Lịch sử đơn hàng trước khi thử lại.",
                    "Kiểm tra đơn hàng", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            string realOrderCode = createdOrder.DisplayOrderCode;
            decimal realSubTotal = createdOrder.TotalAmount;
            decimal realDiscount = createdOrder.DiscountAmount;
            decimal realGrandTotal = createdOrder.FinalAmount;
            if (payMethodCode == 1)
                changeDue = Math.Max(0, grandTotal + changeDue - realGrandTotal);

            _lastCompletedOrder = new OrderItem
            {
                OrderId = createdOrder?.OrderId ?? 0,
                OrderCode = realOrderCode,
                CustomerName = customerNameSnapshot,
                EmployeeName = AuthService.CurrentUser.FullName,
                TotalAmount = realSubTotal,
                DiscountAmount = realDiscount,
                FinalAmount = realGrandTotal,
                PaymentMethod = paymentMethodLabel,
                PaymentMethodCode = payMethodCode,
                OrderDate = createdOrder?.OrderDate ?? DateTime.Now,
                Items = snapshotItems
            };

            // Only clear cart after backend confirms order creation
            PosSessionState.ResetCartAndCustomer();
            RestoreUiFromSessionState();

            if (Window.GetWindow(this) is EmployeeMainWindow mainWin)
                _ = mainWin.RefreshHeaderStatusAsync();

            var receiptWindow = new ReceiptPreviewWindow(
                realOrderCode,
                customerNameSnapshot,
                paymentMethodLabel,
                realSubTotal,
                realDiscount,
                realGrandTotal,
                changeDue,
                snapshotItems,
                AuthService.CurrentUser.FullName,
                _lastCompletedOrder.OrderDate)
            {
                Owner = Window.GetWindow(this)
            };
            receiptWindow.ShowDialog();
            TxtSearch.Focus();
        }
        finally
        {
            SetCheckoutBusy(false);
        }
    }

    private void Page_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.F6)
        {
            if (PosSessionState.CartItems.Any())
                BtnParkOrder_Click(sender, e);
            else if (PosSessionState.ParkedOrders.Any())
                BtnResumeParked_Click(sender, e);
            e.Handled = true;
        }
        else if (e.Key == Key.F7)
        {
            BtnReturnOrder_Click(sender, e);
            e.Handled = true;
        }
        else if (e.Key == Key.F9)
        {
            if (PosSessionState.SelectedPaymentMethod == 2)
                BtnPayQr_Click(sender, e);
            else if (PosSessionState.SelectedPaymentMethod == 3)
                BtnPayCard_Click(sender, e);
            else
                BtnPayCash_Click(sender, e);
            e.Handled = true;
        }
        else if (e.Key == Key.P && (Keyboard.Modifiers & ModifierKeys.Control) == ModifierKeys.Control)
        {
            if (_lastCompletedOrder != null)
            {
                var receiptWindow = new ReceiptPreviewWindow(
                    _lastCompletedOrder.DisplayOrderCode,
                    _lastCompletedOrder.CustomerName,
                    _lastCompletedOrder.PaymentMethod,
                    _lastCompletedOrder.TotalAmount,
                    _lastCompletedOrder.DiscountAmount,
                    _lastCompletedOrder.FinalAmount,
                    0,
                    _lastCompletedOrder.Items,
                    _lastCompletedOrder.EmployeeName,
                    _lastCompletedOrder.OrderDate)
                {
                    Owner = Window.GetWindow(this)
                };
                receiptWindow.ShowDialog();
            }
            else
            {
                MessageBox.Show("Chưa có hóa đơn nào vừa thanh toán để in nhanh.", "In hóa đơn (Ctrl+P)", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            e.Handled = true;
        }
    }
}
