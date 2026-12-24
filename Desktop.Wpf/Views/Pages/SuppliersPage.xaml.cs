using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using SmartSupermarket.POS.Models;
using SmartSupermarket.POS.Services;

namespace SmartSupermarket.POS.Views.Pages;

public partial class SuppliersPage : Page
{
    private readonly ApiService _apiService = new();
    private List<SupplierItem> _allSuppliers = new();
    private SupplierItem? _editing;

    public SuppliersPage()
    {
        InitializeComponent();
        Loaded += async (s, e) => await LoadSuppliersAsync();
    }

    private async Task LoadSuppliersAsync()
    {
        TxtStatus.Text = "Đang tải danh sách nhà cung cấp...";
        TxtStatus.Foreground = (Brush)FindResource("Primary600Brush");

        var (success, message, items) = await _apiService.GetAdminSuppliersAsync();
        _allSuppliers = items;
        ApplyFilter();

        if (!success)
        {
            TxtStatus.Text = message;
            TxtStatus.Foreground = (Brush)FindResource("DangerBrush");
        }
        else
        {
            TxtStatus.Text = $"Đã tải {_allSuppliers.Count} nhà cung cấp.";
            TxtStatus.Foreground = (Brush)FindResource("SuccessBrush");
        }
    }

    private void ApplyFilter()
    {
        string q = TxtSearch.Text?.Trim().ToLowerInvariant() ?? "";
        var filtered = _allSuppliers.Where(s =>
            string.IsNullOrEmpty(q) ||
            s.SupplierName.ToLowerInvariant().Contains(q) ||
            s.Phone.Contains(q)).ToList();
        DgvSuppliers.ItemsSource = filtered;
    }

    private void TxtSearch_TextChanged(object sender, TextChangedEventArgs e) => ApplyFilter();

    private void DgvSuppliers_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (DgvSuppliers.SelectedItem is SupplierItem s)
        {
            _editing = s;
            TxtFormTitle.Text = $"Chỉnh Sửa NCC #{s.SupplierId}";
            TxtName.Text = s.SupplierName;
            TxtContact.Text = s.ContactName;
            TxtPhone.Text = s.Phone;
            TxtEmail.Text = s.Email;
            TxtAddress.Text = s.Address;
            BtnDelete.Visibility = Visibility.Visible;
        }
    }

    private void BtnNewMode_Click(object sender, RoutedEventArgs e)
    {
        _editing = null;
        TxtFormTitle.Text = "Thêm Nhà Cung Cấp Mới";
        TxtName.Clear();
        TxtContact.Clear();
        TxtPhone.Clear();
        TxtEmail.Clear();
        TxtAddress.Clear();
        BtnDelete.Visibility = Visibility.Collapsed;
        TxtName.Focus();
    }

    private async void BtnSave_Click(object sender, RoutedEventArgs e)
    {
        string name = TxtName.Text?.Trim() ?? "";
        if (string.IsNullOrEmpty(name))
        {
            MessageBox.Show("Vui lòng nhập tên nhà cung cấp.", "Thông báo", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        BtnSave.IsEnabled = false;
        try
        {
            var (success, message) = _editing == null
                ? await _apiService.CreateSupplierAsync(name, TxtContact.Text ?? "", TxtPhone.Text ?? "", TxtEmail.Text ?? "", TxtAddress.Text ?? "")
                : await _apiService.UpdateSupplierAsync(_editing, name, TxtContact.Text ?? "", TxtPhone.Text ?? "", TxtEmail.Text ?? "", TxtAddress.Text ?? "");

            if (!success)
            {
                MessageBox.Show(message, "Lỗi lưu nhà cung cấp", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            await LoadSuppliersAsync();
            BtnNewMode_Click(sender, e);
            MessageBox.Show(message, "Thành công", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        finally
        {
            BtnSave.IsEnabled = true;
        }
    }

    private async void BtnDelete_Click(object sender, RoutedEventArgs e)
    {
        if (_editing == null) return;
        if (MessageBox.Show($"Xác nhận xóa / ngưng hợp tác nhà cung cấp [{_editing.SupplierName}]?", "Xác nhận", MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes)
            return;

        var (success, message) = await _apiService.DeleteSupplierAsync(_editing.SupplierId);
        if (!success)
        {
            MessageBox.Show(message, "Lỗi xóa nhà cung cấp", MessageBoxButton.OK, MessageBoxImage.Error);
            return;
        }

        await LoadSuppliersAsync();
        BtnNewMode_Click(sender, e);
        MessageBox.Show(message, "Thành công", MessageBoxButton.OK, MessageBoxImage.Information);
    }

    private async void BtnRefresh_Click(object sender, RoutedEventArgs e) => await LoadSuppliersAsync();

    private async void BtnSupplierProducts_Click(object sender, RoutedEventArgs e)
    {
        if (DgvSuppliers.SelectedItem is not SupplierItem supplier)
        {
            MessageBox.Show("Chọn nhà cung cấp để xem sản phẩm liên kết.");
            return;
        }

        var (products, error) = await _apiService.GetSupplierProductsAsync(supplier.SupplierId);
        if (products is null)
        {
            MessageBox.Show(error);
            return;
        }

        new Windows.AdminDataWindow(this, "Sản phẩm của " + supplier.SupplierName, products,
            ("Sản phẩm", "ProductName", false, null), ("Mã vạch", "Barcode", true, null),
            ("Giá nhập", "PurchasePrice", true, "{0:N0} đ"), ("Ngày giao", "LeadTime", true, null),
            ("SL đặt tối thiểu", "MinimumOrderQuantity", true, null)).ShowDialog();
    }
}
