using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Microsoft.Win32;
using SmartSupermarket.POS.Models;
using SmartSupermarket.POS.Services;
using SmartSupermarket.POS.Views.Windows;

namespace SmartSupermarket.POS.Views.Pages;

public partial class InventoryPage : Page
{
    private readonly ApiService _apiService = new();
    private List<ProductItem> _products = new();
    private List<InventoryBatchItem> _batches = new();
    private bool _isInitialized = false;

    public InventoryPage()
    {
        InitializeComponent();
        _isInitialized = true;
        Loaded += async (s, e) => await LoadDataAsync();
    }

    private async Task LoadDataAsync()
    {
        TxtStatus.Text = "Đang tải dữ liệu tồn kho và lô hàng HSD...";
        TxtStatus.Foreground = (Brush)FindResource("Primary600Brush");

        _products = await _apiService.GetProductsAsync();
        var batchRes = await _apiService.GetInventoryBatchesAsync();
        _batches = batchRes.Data;

        TxtTotalSku.Text = _products.Count.ToString("N0");
        TxtInStock.Text = _products.Count(p => p.Stock >= 10).ToString("N0");
        TxtLowStock.Text = _products.Count(p => p.Stock > 0 && p.Stock < 10).ToString("N0");
        TxtAlertCount.Text = (_products.Count(p => p.Stock <= 0) + _batches.Count(b => b.Status.Contains("Đỏ"))).ToString("N0");

        ApplyFilter();
        TxtStatus.Text = $"Đã tải {_products.Count} SKU và {_batches.Count} lô hàng.";
        TxtStatus.Foreground = (Brush)FindResource("SuccessBrush");
    }

    private void ApplyFilter()
    {
        if (!_isInitialized) return;
        string q = TxtSearch.Text?.Trim().ToLowerInvariant() ?? "";
        string status = (CbStockStatus.SelectedItem as ComboBoxItem)?.Tag?.ToString() ?? "ALL";

        DgvStock.ItemsSource = _products.Where(p =>
        {
            bool matchQ = string.IsNullOrEmpty(q) || p.ProductName.ToLowerInvariant().Contains(q) || p.Barcode.Contains(q);
            bool matchS = status switch
            {
                "IN_STOCK" => p.Stock >= 10,
                "LOW_STOCK" => p.Stock > 0 && p.Stock < 10,
                "OUT_OF_STOCK" => p.Stock <= 0,
                _ => true
            };
            return matchQ && matchS;
        }).ToList();

        DgvBatches.ItemsSource = _batches.Where(b =>
            string.IsNullOrEmpty(q) || b.ProductName.ToLowerInvariant().Contains(q) || b.BatchCode.ToLowerInvariant().Contains(q)).ToList();
    }

    private void TxtSearch_TextChanged(object sender, TextChangedEventArgs e) => ApplyFilter();
    private void CbStockStatus_SelectionChanged(object sender, SelectionChangedEventArgs e) => ApplyFilter();

    private void BtnTab_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button btn || !int.TryParse(btn.Tag?.ToString(), out int tab)) return;
        DgvStock.Visibility = tab == 0 ? Visibility.Visible : Visibility.Collapsed;
        DgvBatches.Visibility = tab == 1 ? Visibility.Visible : Visibility.Collapsed;
        BtnTabStock.Style = (Style)FindResource(tab == 0 ? "TechPrimaryBtn" : "TechSecondaryBtn");
        BtnTabBatches.Style = (Style)FindResource(tab == 1 ? "TechPrimaryBtn" : "TechSecondaryBtn");
    }

    private async void BtnRefresh_Click(object sender, RoutedEventArgs e) => await LoadDataAsync();

    private void BtnQuickAudit_Click(object sender, RoutedEventArgs e)
    {
        var win = Window.GetWindow(this);
        if (win is AdminMainWindow adminWin) adminWin.NavigateTo("Audit");
        else if (win is EmployeeMainWindow empWin) empWin.NavigateToAudit();
    }

    private void BtnExportCsv_Click(object sender, RoutedEventArgs e)
    {
        var items = DgvStock.ItemsSource as List<ProductItem> ?? _products;
        var dlg = new SaveFileDialog { Filter = "CSV File (*.csv)|*.csv", FileName = $"TonKho_{DateTime.Now:yyyyMMdd_HHmm}.csv" };
        if (dlg.ShowDialog() == true)
        {
            var sb = new StringBuilder();
            sb.AppendLine("Mã Vạch,Tên Sản Phẩm,Đơn Giá,Tồn Kho,ĐVT,Trạng Thái");
            foreach (var p in items)
                sb.AppendLine($"\"{p.Barcode}\",\"{p.ProductName}\",\"{p.Price}\",\"{p.Stock}\",\"{p.Unit}\",\"{p.StockStatusLabel}\"");
            File.WriteAllText(dlg.FileName, sb.ToString(), new UTF8Encoding(true));
            MessageBox.Show($"Đã xuất {items.Count} dòng tồn kho ra CSV.", "Xuất CSV", MessageBoxButton.OK, MessageBoxImage.Information);
        }
    }
}
