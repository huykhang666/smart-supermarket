using System.Collections.Generic;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using SmartSupermarket.POS.Models;
using SmartSupermarket.POS.Services;
using Wpf.Ui.Controls;

namespace SmartSupermarket.POS.Views.Windows;

public partial class ProductEditDialog : FluentWindow
{
    private readonly ApiService _apiService = new();
    private readonly ProductItem? _editing;

    public ProductEditDialog(ProductItem? editing = null)
    {
        InitializeComponent();
        _editing = editing;
        if (_editing != null)
        {
            TxtDialogTitle.Text = $"Chỉnh Sửa Sản Phẩm #{_editing.ProductId}";
            TxtName.Text = _editing.ProductName;
            TxtBarcode.Text = _editing.Barcode;
            TxtPrice.Text = ((long)_editing.Price).ToString();
            TxtCostPrice.Text = _editing.CostPrice.HasValue ? ((long)_editing.CostPrice.Value).ToString() : "";
            TxtUnit.Text = _editing.Unit;
        }
        Loaded += async (s, e) => await LoadLookupsAsync();
    }

    private async Task LoadLookupsAsync()
    {
        var catRes = await _apiService.GetCategoryTreeAsync();
        CbCategory.Items.Clear();
        void AddCat(IEnumerable<CategoryTreeItem> nodes)
        {
            foreach (var n in nodes)
            {
                var item = new ComboBoxItem { Content = n.CategoryName, Tag = n.CategoryId };
                if (_editing != null && (_editing.CategoryId == n.CategoryId || _editing.CategoryName == n.CategoryName))
                    item.IsSelected = true;
                CbCategory.Items.Add(item);
                AddCat(n.Children);
            }
        }
        AddCat(catRes.Tree);
        if (CbCategory.SelectedIndex < 0 && CbCategory.Items.Count > 0) CbCategory.SelectedIndex = 0;

        var supRes = await _apiService.GetAdminSuppliersAsync();
        CbSupplier.Items.Clear();
        CbSupplier.Items.Add(new ComboBoxItem { Content = "-- Không chọn --", Tag = null, IsSelected = true });
        foreach (var s in supRes.Items)
        {
            CbSupplier.Items.Add(new ComboBoxItem { Content = s.SupplierName, Tag = s.SupplierId });
        }
    }

    private async void BtnGenerateBarcode_Click(object sender, RoutedEventArgs e)
    {
        var code = await _apiService.GenerateBarcodeAsync();
        if (!string.IsNullOrWhiteSpace(code)) TxtBarcode.Text = code;
    }

    private async void BtnSave_Click(object sender, RoutedEventArgs e)
    {
        string name = TxtName.Text?.Trim() ?? "";
        if (string.IsNullOrEmpty(name))
        {
            TxtStatus.Text = "Vui lòng nhập tên sản phẩm.";
            return;
        }

        if (!decimal.TryParse((TxtPrice.Text ?? "").Replace(",", "").Replace(".", ""), out decimal price) || price <= 0)
        {
            TxtStatus.Text = "Giá bán phải là số lớn hơn 0.";
            return;
        }

        decimal? costPrice = decimal.TryParse((TxtCostPrice.Text ?? "").Replace(",", "").Replace(".", ""), out decimal cp) ? cp : null;
        int categoryId = (CbCategory.SelectedItem as ComboBoxItem)?.Tag is int cid ? cid : 1;
        int? supplierId = (CbSupplier.SelectedItem as ComboBoxItem)?.Tag as int?;
        string barcode = TxtBarcode.Text?.Trim() ?? "";
        string unit = TxtUnit.Text?.Trim() ?? "Cái";

        BtnSave.IsEnabled = false;
        BtnSave.Content = "Đang lưu...";
        TxtStatus.Text = "Đang lưu thông tin sản phẩm...";
        TxtStatus.Foreground = (Brush)FindResource("Primary600Brush");

        try
        {
            bool ok;
            string msg;
            if (_editing == null)
            {
                (ok, msg, _) = await _apiService.CreateProductAsync(name, barcode, categoryId, supplierId, price, costPrice, unit);
            }
            else
            {
                (ok, msg) = await _apiService.UpdateProductAsync(_editing.ProductId, name, barcode, categoryId, supplierId, price, costPrice, unit);
            }

            if (!ok)
            {
                TxtStatus.Text = msg;
                TxtStatus.Foreground = (Brush)FindResource("DangerBrush");
                return;
            }

            System.Windows.MessageBox.Show(msg, "Thành công", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Information);
            DialogResult = true;
            Close();
        }
        finally
        {
            BtnSave.IsEnabled = true;
            BtnSave.Content = "Lưu sản phẩm";
        }
    }

    private void BtnCancel_Click(object sender, RoutedEventArgs e) { DialogResult = false; Close(); }
    private void TitleBar_MouseDown(object sender, MouseButtonEventArgs e) { if (e.ChangedButton == MouseButton.Left) DragMove(); }
}
