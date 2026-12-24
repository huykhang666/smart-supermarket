using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;
using SmartSupermarket.POS.Models;
using SmartSupermarket.POS.Services;
using SmartSupermarket.POS.Views.Windows;

namespace SmartSupermarket.POS.Views.Pages;

public partial class ProductsPage : Page
{
    private readonly ApiService _apiService = new();
    private List<ProductItem> _allProducts = new();
    private List<InventoryBatchItem> _allBatches = new();
    private bool _isInitialized = false;

    public ProductsPage()
    {
        InitializeComponent();
        _isInitialized = true;
        var role = AuthService.CurrentUser.Role ?? "Staff";
        if (role.Equals("Admin", StringComparison.OrdinalIgnoreCase) || role.Equals("Manager", StringComparison.OrdinalIgnoreCase))
        {
            PnlAdminProductActions.Visibility = Visibility.Visible;
        }
        Loaded += async (s, e) => await LoadProductsAsync();
    }

    private async Task LoadProductsAsync()
    {
        try
        {
            _allProducts = await _apiService.GetProductsAsync();
            var batchRes = await _apiService.GetInventoryBatchesAsync();
            _allBatches = batchRes.Success ? batchRes.Data : new List<InventoryBatchItem>();

            if (TxtTotalProductsCount != null)
                TxtTotalProductsCount.Text = $"{_allProducts.Count:N0}";

            if (TxtLowStockCount != null)
                TxtLowStockCount.Text = $"{_allProducts.Count(p => p.Stock > 0 && p.Stock < 10):N0}";

            int nearExpCount = _allBatches.Count(b => b.Status.Contains("Đỏ", StringComparison.OrdinalIgnoreCase) || b.Status.Contains("Cam", StringComparison.OrdinalIgnoreCase));
            if (nearExpCount == 0) nearExpCount = _allProducts.Count(p => p.IsNearExpiry);
            if (TxtNearExpiryCount != null)
                TxtNearExpiryCount.Text = $"{nearExpCount:N0}";

            int expiredCount = _allProducts.Count(p => p.IsExpired);
            if (TxtExpiredCount != null)
                TxtExpiredCount.Text = $"{expiredCount:N0}";

            ApplyFilter();
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Không thể tải danh mục sản phẩm từ máy chủ: {ex.Message}", "Lỗi Kết Nối", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private void ApplyFilter()
    {
        if (!_isInitialized || DgvProducts == null) return;

        string query = TxtSearch?.Text?.Trim().ToLowerInvariant() ?? "";
        string cat = (CbCategory?.SelectedItem as ComboBoxItem)?.Tag?.ToString() ?? "";
        if (cat == "ALL") cat = "";

        string stockFilter = (CbStockFilter?.SelectedItem as ComboBoxItem)?.Tag?.ToString() ?? "ALL";

        var filtered = _allProducts.Where(p =>
        {
            bool matchCat = string.IsNullOrEmpty(cat) || p.CategoryName.Contains(cat, StringComparison.OrdinalIgnoreCase);
            bool matchQuery = string.IsNullOrEmpty(query) ||
                              p.ProductName.ToLowerInvariant().Contains(query) ||
                              p.Barcode.Contains(query);
            bool matchStock = stockFilter switch
            {
                "IN_STOCK" => p.Stock >= 10,
                "LOW_STOCK" => p.Stock > 0 && p.Stock < 10,
                "OUT_OF_STOCK" => p.Stock <= 0,
                _ => true
            };
            return matchCat && matchQuery && matchStock;
        }).ToList();

        DgvProducts.ItemsSource = filtered;

        var filteredBatches = _allBatches.Where(b =>
            string.IsNullOrEmpty(query) ||
            b.ProductName.ToLowerInvariant().Contains(query) ||
            b.BatchCode.ToLowerInvariant().Contains(query)).ToList();
        DgvBatches.ItemsSource = filteredBatches;
    }

    private void TxtSearch_TextChanged(object sender, TextChangedEventArgs e)
    {
        if (_isInitialized) ApplyFilter();
    }

    private void CbCategory_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_isInitialized) ApplyFilter();
    }

    private void CbStockFilter_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_isInitialized) ApplyFilter();
    }

    private void BtnTabProducts_Click(object sender, RoutedEventArgs e)
    {
        DgvProducts.Visibility = Visibility.Visible;
        DgvBatches.Visibility = Visibility.Collapsed;
        BtnTabProducts.Style = (Style)FindResource("TechPrimaryBtn");
        BtnTabBatches.Style = (Style)FindResource("TechSecondaryBtn");
    }

    private void BtnTabBatches_Click(object sender, RoutedEventArgs e)
    {
        DgvProducts.Visibility = Visibility.Collapsed;
        DgvBatches.Visibility = Visibility.Visible;
        BtnTabProducts.Style = (Style)FindResource("TechSecondaryBtn");
        BtnTabBatches.Style = (Style)FindResource("TechPrimaryBtn");
    }

    private async void BtnRefresh_Click(object sender, RoutedEventArgs e) => await LoadProductsAsync();

    private void BtnCreateImportOrder_Click(object sender, RoutedEventArgs e)
    {
        var win = Window.GetWindow(this);
        if (win is EmployeeMainWindow mainWin) mainWin.NavigateToImport();
        else if (win is AdminMainWindow adminWin) adminWin.NavigateTo("Import");
    }

    private void BtnQuickAudit_Click(object sender, RoutedEventArgs e)
    {
        var win = Window.GetWindow(this);
        if (win is EmployeeMainWindow mainWin) mainWin.NavigateToAudit();
        else if (win is AdminMainWindow adminWin) adminWin.NavigateTo("Audit");
    }

    private async void BtnAddProduct_Click(object sender, RoutedEventArgs e)
    {
        var dlg = new ProductEditDialog { Owner = Window.GetWindow(this) };
        if (dlg.ShowDialog() == true) await LoadProductsAsync();
    }

    private async void BtnEditProduct_Click(object sender, RoutedEventArgs e)
    {
        if (DgvProducts.SelectedItem is not ProductItem prod)
        {
            MessageBox.Show("Vui lòng chọn một sản phẩm trong bảng để sửa.", "Thông báo", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }
        var dlg = new ProductEditDialog(prod) { Owner = Window.GetWindow(this) };
        if (dlg.ShowDialog() == true) await LoadProductsAsync();
    }

    private async void BtnDeleteProduct_Click(object sender, RoutedEventArgs e)
    {
        if (DgvProducts.SelectedItem is not ProductItem prod)
        {
            MessageBox.Show("Vui lòng chọn một sản phẩm trong bảng để xóa.", "Thông báo", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }
        if (MessageBox.Show($"Xác nhận xóa sản phẩm [{prod.ProductName}]?", "Xóa sản phẩm", MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes)
            return;

        var (ok, msg) = await _apiService.DeleteProductAsync(prod.ProductId);
        if (!ok)
        {
            MessageBox.Show(msg, "Lỗi xóa sản phẩm", MessageBoxButton.OK, MessageBoxImage.Error);
            return;
        }
        await LoadProductsAsync();
        MessageBox.Show(msg, "Thành công", MessageBoxButton.OK, MessageBoxImage.Information);
    }

    private void BtnExportExpiryReport_Click(object sender, RoutedEventArgs e)
    {
        var items = DgvProducts.ItemsSource as List<ProductItem> ?? _allProducts;
        if (!items.Any())
        {
            MessageBox.Show("Không có dữ liệu kho hàng để xuất.", "Thông báo", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        var dlg = new SaveFileDialog
        {
            Filter = "CSV File (*.csv)|*.csv",
            FileName = $"BaoCao_KhoHang_{DateTime.Now:yyyyMMdd_HHmm}.csv"
        };

        if (dlg.ShowDialog() == true)
        {
            try
            {
                var sb = new StringBuilder();
                sb.AppendLine("Mã Vạch,Tên Hàng Hóa,Danh Mục,Đơn Giá,Tồn Kho,Đơn Vị,Trạng Thái");
                foreach (var p in items)
                {
                    sb.AppendLine($"\"{p.Barcode}\",\"{p.ProductName}\",\"{p.CategoryName}\",\"{p.Price}\",\"{p.Stock}\",\"{p.Unit}\",\"{p.StockStatusLabel}\"");
                }
                File.WriteAllText(dlg.FileName, sb.ToString(), new UTF8Encoding(true));
                MessageBox.Show($"Đã xuất thành công {items.Count} sản phẩm ra file CSV:\n{dlg.FileName}", "Xuất báo cáo kho", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi xuất file CSV: {ex.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }
}
