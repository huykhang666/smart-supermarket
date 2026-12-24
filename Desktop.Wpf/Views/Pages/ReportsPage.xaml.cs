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

public partial class ReportsPage : Page
{
    private readonly ApiService _apiService = new();
    private List<BestSellerReportItem> _bestSellers = new();
    private int _activeTab = 0;
    private int _loadVersion;
    private InventoryExpiryData? _inventoryReport;
    private CashierReportData? _cashierReport;
    private DateTime _cashierReportDate;
    private int _bestSellerDays;

    public ReportsPage()
    {
        InitializeComponent();
        DpStart.SelectedDate = DateTime.Today.AddDays(-6);
        DpEnd.SelectedDate = DateTime.Today;
        Loaded += async (s, e) => await LoadReportsAsync();
    }

    private async Task LoadReportsAsync()
    {
        var start = DpStart.SelectedDate ?? DateTime.Today.AddDays(-6);
        var end = DpEnd.SelectedDate ?? DateTime.Today;

        int version = ++_loadVersion;
        if (start > end)
        {
            TxtStatus.Text = "Ngày bắt đầu phải trước hoặc bằng ngày kết thúc.";
            TxtStatus.Foreground = (Brush)FindResource("DangerBrush");
            return;
        }

        TxtStatus.Text = $"Đang tải báo cáo từ {start:dd/MM/yyyy} đến {end:dd/MM/yyyy}...";
        TxtStatus.Foreground = (Brush)FindResource("Primary600Brush");

        var revenue = _apiService.GetRevenueProfitReportAsync(start, end);
        var best = _apiService.GetBestSellersReportAsync(start, end, 20);
        var inventory = _apiService.GetInventoryExpiryReportAsync();
        var shifts = _apiService.GetShiftHistoryAsync(start, end);
        var cashiers = _apiService.GetCashierReportAsync(end);
        await Task.WhenAll(revenue, best, inventory, shifts, cashiers);
        if (version != _loadVersion) return;

        var revRes = await revenue;
        var summary = revRes.Summary;
        TxtRevTotal.Text = summary is null ? "—" : $"{summary.TotalRevenue:N0} đ";
        TxtGrossProfit.Text = summary is null ? "—" : $"{summary.GrossProfit:N0} đ ({summary.ProfitMargin:0.#}%)";
        TxtOrderAvg.Text = summary is null ? "—" : $"{summary.TotalOrders} đơn • {summary.AvgOrderValue:N0} đ";
        TxtTotalLoss.Text = summary is null ? "—" : $"{summary.TotalLoss:N0} đ";
        TxtCashBreakdown.Text = summary is null ? "—" : $"{summary.CashSales:N0} đ";
        TxtQrBreakdown.Text = summary is null ? "—" : $"{summary.QrSales:N0} đ";
        TxtCardBreakdown.Text = summary is null ? "—" : $"{summary.CardSales:N0} đ";

        var bestRes = await best;
        _bestSellers = bestRes.Success ? bestRes.Items : new();
        _bestSellerDays = (end.Date - start.Date).Days + 1;
        DgvBestSellers.ItemsSource = _bestSellers;
        TxtBestSellersEmpty.Visibility = bestRes.Success && _bestSellers.Count == 0 ? Visibility.Visible : Visibility.Collapsed;

        var inventoryRes = await inventory;
        _inventoryReport = inventoryRes.Data;
        DgvExpiryReport.ItemsSource = _inventoryReport?.ExpiringBatches;
        TxtExpiryEmpty.Visibility = _inventoryReport?.ExpiringBatches.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        BtnSlowMoving.IsEnabled = _inventoryReport is not null;

        var shiftRes = await shifts;
        DgvShiftReport.ItemsSource = shiftRes.Success ? shiftRes.Sessions : null;
        TxtShiftEmpty.Visibility = shiftRes.Success && shiftRes.Sessions.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        var cashierRes = await cashiers;
        _cashierReport = cashierRes.Data;
        _cashierReportDate = end;
        BtnCashierSummary.IsEnabled = _cashierReport is not null;

        var errors = new List<string>();
        if (!revRes.Success) errors.Add($"Doanh thu: {revRes.Message}");
        if (!bestRes.Success) errors.Add($"Top bán chạy: {bestRes.Message}");
        if (_inventoryReport is null) errors.Add($"Tồn kho: {inventoryRes.Error}");
        if (!shiftRes.Success) errors.Add($"Lịch sử ca: {shiftRes.Message}");
        if (_cashierReport is null) errors.Add($"Đối soát thu ngân: {cashierRes.Error}");

        TxtStatus.Text = errors.Count == 0
            ? $"Đã tải báo cáo. Top bán chạy dùng {_bestSellerDays} ngày gần nhất. Đối soát thu ngân theo ngày {end:dd/MM/yyyy}."
            : string.Join("\n", errors);
        TxtStatus.Foreground = (Brush)FindResource(errors.Count == 0 ? "SuccessBrush" : "DangerBrush");
    }

    private void BtnSlowMoving_Click(object sender, RoutedEventArgs e)
    {
        if (_inventoryReport is null) return;

        new Windows.AdminDataWindow(this, "Hàng chậm luân chuyển", _inventoryReport.SlowMovingItems,
            ("Sản phẩm", "ProductName", false, null), ("Mã vạch", "Barcode", true, null),
            ("Tồn kho", "QuantityOnHand", true, null), ("Bán 30 ngày", "SoldLast30Days", true, null),
            ("Giá trị tồn", "InventoryValue", true, "{0:N0} đ")).ShowDialog();
    }

    private void BtnCashierSummary_Click(object sender, RoutedEventArgs e)
    {
        if (_cashierReport is null) return;

        var report = _cashierReport;
        var date = _cashierReportDate;
        var dialog = new Windows.AdminDataWindow(this, $"Đối soát thu ngân · {date:dd/MM/yyyy}", report.Cashiers,
            ("Thu ngân", "FullName", false, null), ("Số đơn", "TotalOrders", true, null),
            ("Doanh thu", "TotalRevenue", true, "{0:N0} đ"), ("Tiền mặt", "CashAmount", true, "{0:N0} đ"),
            ("VietQR", "QrAmount", true, "{0:N0} đ"), ("Thẻ", "CardAmount", true, "{0:N0} đ"));
        dialog.AddAction("Tổng hợp theo ca", (_, _) =>
            new Windows.AdminDataWindow(dialog, $"Tổng hợp theo ca · {date:dd/MM/yyyy}", report.Shifts,
                ("Tên ca", "ShiftName", false, null), ("Giờ", "TimeRange", true, null), ("Số đơn", "TotalOrders", true, null),
                ("Doanh thu", "TotalRevenue", true, "{0:N0} đ"), ("Tiền mặt", "CashAmount", true, "{0:N0} đ"),
                ("Không tiền mặt", "NonCashAmount", true, "{0:N0} đ")).ShowDialog());
        dialog.ShowDialog();
    }

    private void BtnTab_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button btn || !int.TryParse(btn.Tag?.ToString(), out int tab)) return;
        _activeTab = tab;
        BtnSlowMoving.Visibility = tab == 2 ? Visibility.Visible : Visibility.Collapsed;
        BtnCashierSummary.Visibility = tab == 3 ? Visibility.Visible : Visibility.Collapsed;

        PnlTab0.Visibility = tab == 0 ? Visibility.Visible : Visibility.Collapsed;
        PnlTab1.Visibility = tab == 1 ? Visibility.Visible : Visibility.Collapsed;
        PnlTab2.Visibility = tab == 2 ? Visibility.Visible : Visibility.Collapsed;
        PnlTab3.Visibility = tab == 3 ? Visibility.Visible : Visibility.Collapsed;

        BtnTab0.Style = (Style)FindResource(tab == 0 ? "TechPrimaryBtn" : "TechSecondaryBtn");
        BtnTab1.Style = (Style)FindResource(tab == 1 ? "TechPrimaryBtn" : "TechSecondaryBtn");
        BtnTab2.Style = (Style)FindResource(tab == 2 ? "TechPrimaryBtn" : "TechSecondaryBtn");
        BtnTab3.Style = (Style)FindResource(tab == 3 ? "TechPrimaryBtn" : "TechSecondaryBtn");
    }

    private async void BtnQuick7_Click(object sender, RoutedEventArgs e)
    {
        DpStart.SelectedDate = DateTime.Today.AddDays(-6);
        DpEnd.SelectedDate = DateTime.Today;
        await LoadReportsAsync();
    }

    private async void BtnQuick30_Click(object sender, RoutedEventArgs e)
    {
        DpStart.SelectedDate = DateTime.Today.AddDays(-29);
        DpEnd.SelectedDate = DateTime.Today;
        await LoadReportsAsync();
    }

    private async void BtnLoadReports_Click(object sender, RoutedEventArgs e) => await LoadReportsAsync();

    private void BtnExportCsv_Click(object sender, RoutedEventArgs e)
    {
        var dlg = new SaveFileDialog { Filter = "CSV File (*.csv)|*.csv", FileName = $"BaoCao_TopBanChay_{DateTime.Now:yyyyMMdd_HHmm}.csv" };
        if (dlg.ShowDialog() == true)
        {
            var sb = new StringBuilder();
            sb.AppendLine("Top,Mã Vạch,Tên Sản Phẩm,Số Lượng Bán,Doanh Thu");
            foreach (var b in _bestSellers)
                sb.AppendLine($"\"{b.Rank}\",\"{b.Barcode}\",\"{b.ProductName}\",\"{b.TotalQuantity}\",\"{b.TotalRevenue}\"");
            File.WriteAllText(dlg.FileName, sb.ToString(), new UTF8Encoding(true));
            MessageBox.Show($"Đã xuất {_bestSellers.Count} dòng báo cáo ra CSV.", "Xuất CSV", MessageBoxButton.OK, MessageBoxImage.Information);
        }
    }
}
