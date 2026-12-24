using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using SmartSupermarket.POS.Models;
using SmartSupermarket.POS.Services;

namespace SmartSupermarket.POS.Views.Pages;

public partial class CategoriesPage : Page
{
    private readonly ApiService _apiService = new();
    private List<CategoryTreeItem> _flatCategories = new();
    private CategoryTreeItem? _editingCategory;

    public CategoriesPage()
    {
        InitializeComponent();
        Loaded += async (s, e) => await LoadTreeAsync();
    }

    private async Task LoadTreeAsync()
    {
        TxtStatus.Text = "Đang tải cây danh mục...";
        TxtStatus.Foreground = (Brush)FindResource("Primary600Brush");

        var (success, message, tree) = await _apiService.GetCategoryTreeAsync();
        TvCategories.ItemsSource = tree;

        _flatCategories = new List<CategoryTreeItem>();
        void Flatten(IEnumerable<CategoryTreeItem> nodes)
        {
            foreach (var n in nodes)
            {
                _flatCategories.Add(n);
                Flatten(n.Children);
            }
        }
        Flatten(tree);

        CbParentCat.Items.Clear();
        CbParentCat.Items.Add(new ComboBoxItem { Content = "-- Không có (Danh mục gốc) --", Tag = null, IsSelected = true });
        foreach (var c in _flatCategories)
        {
            CbParentCat.Items.Add(new ComboBoxItem { Content = c.CategoryName, Tag = c.CategoryId });
        }

        if (!success)
        {
            TxtStatus.Text = message;
            TxtStatus.Foreground = (Brush)FindResource("DangerBrush");
        }
        else
        {
            TxtStatus.Text = $"Đã tải {_flatCategories.Count} danh mục.";
            TxtStatus.Foreground = (Brush)FindResource("SuccessBrush");
        }
    }

    private void TvCategories_SelectedItemChanged(object sender, RoutedPropertyChangedEventArgs<object> e)
    {
        if (e.NewValue is CategoryTreeItem cat)
        {
            _editingCategory = cat;
            TxtFormTitle.Text = $"Chỉnh Sửa Danh Mục #{cat.CategoryId}";
            TxtCatName.Text = cat.CategoryName;
            TxtCatDesc.Text = cat.Description ?? "";
            BtnDeleteCat.Visibility = Visibility.Visible;

            foreach (ComboBoxItem item in CbParentCat.Items)
            {
                if ((item.Tag == null && cat.ParentId == null) ||
                    (item.Tag is int pid && cat.ParentId.HasValue && pid == cat.ParentId.Value))
                {
                    CbParentCat.SelectedItem = item;
                    break;
                }
            }
        }
    }

    private void BtnNewMode_Click(object sender, RoutedEventArgs e)
    {
        _editingCategory = null;
        TxtFormTitle.Text = "Thêm Danh Mục Mới";
        TxtCatName.Clear();
        TxtCatDesc.Clear();
        CbParentCat.SelectedIndex = 0;
        BtnDeleteCat.Visibility = Visibility.Collapsed;
        TxtCatName.Focus();
    }

    private async void BtnSave_Click(object sender, RoutedEventArgs e)
    {
        string name = TxtCatName.Text?.Trim() ?? "";
        if (string.IsNullOrEmpty(name))
        {
            MessageBox.Show("Vui lòng nhập tên danh mục.", "Thông báo", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        int? parentId = (CbParentCat.SelectedItem as ComboBoxItem)?.Tag as int?;
        string desc = TxtCatDesc.Text?.Trim() ?? "";

        BtnSaveCat.IsEnabled = false;
        try
        {
            var (success, message) = _editingCategory == null
                ? await _apiService.CreateCategoryAsync(name, parentId, desc)
                : await _apiService.UpdateCategoryAsync(_editingCategory.CategoryId, name, parentId, desc);

            if (!success)
            {
                MessageBox.Show(message, "Lỗi lưu danh mục", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            await LoadTreeAsync();
            BtnNewMode_Click(sender, e);
            MessageBox.Show(message, "Thành công", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        finally
        {
            BtnSaveCat.IsEnabled = true;
        }
    }

    private async void BtnDelete_Click(object sender, RoutedEventArgs e)
    {
        if (_editingCategory == null) return;
        if (MessageBox.Show($"Xác nhận xóa danh mục [{_editingCategory.CategoryName}]?", "Xóa danh mục", MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes)
            return;

        var (success, message) = await _apiService.DeleteCategoryAsync(_editingCategory.CategoryId);
        if (!success)
        {
            MessageBox.Show(message, "Không thể xóa danh mục", MessageBoxButton.OK, MessageBoxImage.Error);
            return;
        }

        await LoadTreeAsync();
        BtnNewMode_Click(sender, e);
        MessageBox.Show(message, "Thành công", MessageBoxButton.OK, MessageBoxImage.Information);
    }

    private async void BtnRefresh_Click(object sender, RoutedEventArgs e) => await LoadTreeAsync();
}
