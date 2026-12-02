using System.Collections.Generic;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using SmartSupermarket.POS.Models;
using SmartSupermarket.POS.Services;
using Wpf.Ui.Controls;

namespace SmartSupermarket.POS.Views.Windows;

public partial class PromotionSelectDialog : FluentWindow
{
    private readonly ApiService _apiService = new();
    private readonly decimal _subTotal;
    private readonly List<CartItem> _cartItems;

    public ApplyPromotionResult? AppliedResult { get; private set; }

    public PromotionSelectDialog(decimal subTotal, List<CartItem> cartItems)
    {
        InitializeComponent();
        _subTotal = subTotal;
        _cartItems = cartItems;
        TxtCartSummary.Text = $"Tổng tạm tính giỏ hàng: {_subTotal:N0} đ";
        Loaded += async (s, e) => await LoadPromotionsAsync();
    }

    private async Task LoadPromotionsAsync()
    {
        TxtStatus.Text = "Đang tải danh sách khuyến mãi từ máy chủ...";
        TxtStatus.Foreground = (Brush)FindResource("TextSecondaryBrush");

        var (success, message, items) = await _apiService.GetActivePromotionsAsync();
        DgvPromotions.ItemsSource = items;

        if (!success)
        {
            TxtStatus.Text = $"Không thể tải khuyến mãi: {message}";
            TxtStatus.Foreground = (Brush)FindResource("DangerBrush");
        }
        else if (items.Count == 0)
        {
            TxtStatus.Text = "Hiện chưa có chương trình khuyến mãi nào đang hiệu lực.";
            TxtStatus.Foreground = (Brush)FindResource("WarningBrush");
        }
        else
        {
            TxtStatus.Text = $"Tìm thấy {items.Count} chương trình đang hiệu lực. Chọn \"Áp dụng\" để kiểm tra điều kiện.";
            TxtStatus.Foreground = (Brush)FindResource("SuccessBrush");
        }
    }

    private async void BtnApplyRow_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not System.Windows.Controls.Button btn || btn.Tag is not PromotionItem promo) return;

        btn.IsEnabled = false;
        TxtStatus.Text = $"Đang kiểm tra điều kiện mã [{promo.PromotionCode}]...";
        TxtStatus.Foreground = (Brush)FindResource("Primary600Brush");

        try
        {
            var res = await _apiService.ApplyPromotionAsync(promo.PromotionCode, _subTotal, _cartItems);
            if (res.IsSuccess)
            {
                AppliedResult = res;
                TxtStatus.Text = $"Áp dụng thành công [{promo.PromotionCode}]: Giảm {res.DiscountAmount:N0} đ.";
                TxtStatus.Foreground = (Brush)FindResource("SuccessBrush");
                DialogResult = true;
                Close();
            }
            else
            {
                TxtStatus.Text = $"Chưa đủ điều kiện ({promo.PromotionCode}): {res.Message}";
                TxtStatus.Foreground = (Brush)FindResource("DangerBrush");
            }
        }
        finally
        {
            btn.IsEnabled = true;
        }
    }

    private async void BtnRefresh_Click(object sender, RoutedEventArgs e) => await LoadPromotionsAsync();
    private void BtnClose_Click(object sender, RoutedEventArgs e) { DialogResult = false; Close(); }
    private void TitleBar_MouseDown(object sender, MouseButtonEventArgs e) { if (e.ChangedButton == MouseButton.Left) DragMove(); }
}
