using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Microsoft.Win32;
using SmartSupermarket.POS.Models;
using SmartSupermarket.POS.Services;

namespace SmartSupermarket.POS.Views.Pages;

public partial class PromotionsPage : Page
{
    private readonly ApiService _apiService = new();
    private List<PromotionItem> _promos = new();

    public PromotionsPage()
    {
        InitializeComponent();
        Loaded += async (s, e) => await LoadDataAsync();
    }

    private async Task LoadDataAsync()
    {
        TxtStatus.Text = "Đang tải chương trình khuyến mãi & quy tắc cận hạn...";
        TxtStatus.Foreground = (Brush)FindResource("Primary600Brush");

        var pRes = await _apiService.GetAllPromotionsAsync();
        _promos = pRes.Items;
        DgvPromotions.ItemsSource = _promos;
        TxtPromosEmpty.Visibility = _promos.Count == 0 ? Visibility.Visible : Visibility.Collapsed;

        var dRes = await _apiService.GetDiscountRulesAndExpiringAsync();
        DgvRules.ItemsSource = dRes.Rules;
        TxtRulesEmpty.Visibility = dRes.Rules.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        DgvExpiring.ItemsSource = dRes.Expiring;
        TxtExpiringEmpty.Visibility = dRes.Expiring.Count == 0 ? Visibility.Visible : Visibility.Collapsed;

        TxtStatus.Text = pRes.Success
            ? $"Đã tải {_promos.Count} khuyến mãi, {dRes.Rules.Count} quy tắc giảm giá và {dRes.Expiring.Count} sản phẩm cận hạn."
            : pRes.Message;
        TxtStatus.Foreground = (Brush)FindResource(pRes.Success ? "SuccessBrush" : "DangerBrush");
    }

    private void BtnTab_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button btn || !int.TryParse(btn.Tag?.ToString(), out int tab)) return;
        PnlPromotions.Visibility = tab == 0 ? Visibility.Visible : Visibility.Collapsed;
        PnlExpiring.Visibility = tab == 1 ? Visibility.Visible : Visibility.Collapsed;
        BtnTabPromos.Style = (Style)FindResource(tab == 0 ? "TechPrimaryBtn" : "TechSecondaryBtn");
        BtnTabExpiring.Style = (Style)FindResource(tab == 1 ? "TechPrimaryBtn" : "TechSecondaryBtn");
    }

    private async void BtnCreatePromo_Click(object sender, RoutedEventArgs e)
    {
        string code = TxtPromoCode.Text?.Trim() ?? "";
        string name = TxtPromoName.Text?.Trim() ?? "";
        if (string.IsNullOrEmpty(code) || string.IsNullOrEmpty(name))
        {
            MessageBox.Show("Vui lòng nhập Mã Voucher và Tên chương trình.", "Thông báo", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }
        decimal val = decimal.TryParse(TxtPromoVal.Text?.Trim(), out decimal v) ? v : 0;
        decimal minOrder = decimal.TryParse(TxtMinOrder.Text?.Trim(), out decimal m) ? m : 0;
        string type = (CbPromoType.SelectedItem as ComboBoxItem)?.Tag?.ToString() ?? "Percentage";

        var (ok, msg) = await _apiService.CreatePromotionAsync(code, name, type, val, minOrder, DateTime.Today, DateTime.Today.AddMonths(1));
        if (!ok) { MessageBox.Show(msg, "Lỗi tạo khuyến mãi", MessageBoxButton.OK, MessageBoxImage.Error); return; }

        TxtPromoCode.Clear();
        TxtPromoName.Clear();
        await LoadDataAsync();
        MessageBox.Show(msg, "Thành công", MessageBoxButton.OK, MessageBoxImage.Information);
    }

    private async void BtnDeletePromo_Click(object sender, RoutedEventArgs e)
    {
        if (DgvPromotions.SelectedItem is not PromotionItem promo) return;
        if (MessageBox.Show($"Xóa mã [{promo.PromotionCode}]?", "Xác nhận", MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes) return;
        var (ok, msg) = await _apiService.DeletePromotionAsync(promo.PromotionId);
        if (!ok) { MessageBox.Show(msg, "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error); return; }
        await LoadDataAsync();
    }

    private async void BtnCreateRule_Click(object sender, RoutedEventArgs e)
    {
        string name = TxtRuleName.Text?.Trim() ?? "Xả hàng cận date";
        int days = int.TryParse(TxtRuleDays.Text?.Trim(), out int d) ? d : 7;
        decimal pct = decimal.TryParse(TxtRulePercent.Text?.Trim(), out decimal p) ? p : 20;
        var (ok, msg) = await _apiService.CreateDiscountRuleAsync(name, days, pct);
        if (!ok) { MessageBox.Show(msg, "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error); return; }
        await LoadDataAsync();
    }

    private async void BtnDeleteRule_Click(object sender, RoutedEventArgs e)
    {
        if (DgvRules.SelectedItem is not DiscountRuleItem rule) return;
        var (ok, msg) = await _apiService.DeleteDiscountRuleAsync(rule.RuleId);
        if (!ok) { MessageBox.Show(msg, "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error); return; }
        await LoadDataAsync();
    }

    private void BtnExportCsv_Click(object sender, RoutedEventArgs e)
    {
        var dlg = new SaveFileDialog { Filter = "CSV File (*.csv)|*.csv", FileName = $"KhuyenMai_{DateTime.Now:yyyyMMdd_HHmm}.csv" };
        if (dlg.ShowDialog() == true)
        {
            var sb = new StringBuilder();
            sb.AppendLine("Mã Code,Tên Chương Trình,Mức Giảm,Điều Kiện");
            foreach (var p in _promos)
                sb.AppendLine($"\"{p.PromotionCode}\",\"{p.PromotionName}\",\"{p.DiscountDisplay}\",\"{p.ConditionDisplay}\"");
            File.WriteAllText(dlg.FileName, sb.ToString(), new UTF8Encoding(true));
            MessageBox.Show($"Đã xuất {_promos.Count} khuyến mãi ra CSV.", "Xuất CSV", MessageBoxButton.OK, MessageBoxImage.Information);
        }
    }

    private async void BtnRefresh_Click(object sender, RoutedEventArgs e) => await LoadDataAsync();
}
