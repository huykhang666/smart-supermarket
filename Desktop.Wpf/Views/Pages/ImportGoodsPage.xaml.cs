using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Media;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using SmartSupermarket.POS.Models;
using SmartSupermarket.POS.Services;

namespace SmartSupermarket.POS.Views.Pages;

public partial class ImportGoodsPage : Page
{
    private readonly ApiService _apiService = new();
    private readonly ObservableCollection<ImportScanItem> _items = new();
    private List<ProductItem> _catalog = new();
    private bool _isSubmitting = false;

    public ImportGoodsPage()
    {
        InitializeComponent();
        DgvImportItems.ItemsSource = _items;
        BtnConfirmImport.IsEnabled = false;
        BtnReceipts.Visibility = AuthService.CanManage ? Visibility.Visible : Visibility.Collapsed;
        Loaded += async (s, e) =>
        {
            _catalog = await _apiService.GetProductsAsync();
            TxtScanBarcode.Focus();
            UpdateSummary();
            var selected = CbSupplier.SelectedItem as SupplierOption;
            var (message, suppliers) = await _apiService.GetSuppliersAsync();
            CbSupplier.ItemsSource = suppliers;
            CbSupplier.SelectedItem = suppliers.Find(supplier => supplier.SupplierId == selected?.SupplierId);
            CbSupplier.IsEnabled = suppliers.Count > 0;
            TxtSupplierPlaceholder.Text = suppliers.Count > 0 ? "Chọn nhà cung cấp" : "Không có danh sách nhà cung cấp";
            BtnConfirmImport.IsEnabled = AuthService.CanManage && suppliers.Count > 0;

            TxtStatus.Text = !string.IsNullOrEmpty(message)
                ? message
                : AuthService.CanManage
                    ? "Chọn nhà cung cấp trước khi xác nhận."
                    : "Xác nhận nhập kho yêu cầu tài khoản quản lý hoặc quản trị viên.";
        };
    }

    private async void TxtScanBarcode_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
        {
            await ProcessScanAsync();
            e.Handled = true;
        }
    }

    private async void BtnScanAdd_Click(object sender, RoutedEventArgs e) => await ProcessScanAsync();

    private async Task ProcessScanAsync()
    {
        string code = (TxtScanBarcode.Text ?? "").Trim();
        if (string.IsNullOrEmpty(code)) return;

        var prod = _catalog.FirstOrDefault(p => p.Barcode.Equals(code, StringComparison.OrdinalIgnoreCase));
        if (prod == null)
        {
            prod = await _apiService.GetProductByBarcodeAsync(code);
        }

        if (prod == null)
        {
            TxtStatus.Text = $"Không tìm thấy mã vạch [{code}] trong danh mục.";
            TxtStatus.Foreground = (Brush)FindResource("DangerBrush");
            MessageBox.Show($"Mã vạch \"{code}\" chưa có trong danh mục sản phẩm.\nVui lòng kiểm tra lại hoặc tạo sản phẩm mới ở phân hệ Admin.", "Không tìm thấy sản phẩm", MessageBoxButton.OK, MessageBoxImage.Warning);
            TxtScanBarcode.SelectAll();
            TxtScanBarcode.Focus();
            return;
        }

        var existing = _items.FirstOrDefault(x => x.ProductId == prod.ProductId);
        if (existing != null)
        {
            existing.ScannedQty++;
        }
        else
        {
            _items.Add(new ImportScanItem
            {
                ProductId = prod.ProductId,
                Barcode = prod.Barcode,
                ProductName = prod.ProductName,
                Unit = prod.Unit,
                ExpectedQty = 0,
                ScannedQty = 1,
                CostPrice = prod.CostPrice ?? 0
            });
        }

        if (AppSettingsService.Current.BeepOnScan)
        {
            try { SystemSounds.Beep.Play(); } catch { }
        }

        TxtStatus.Text = $"Đã thêm: {prod.ProductName}";
        TxtStatus.Foreground = (Brush)FindResource("SuccessBrush");
        TxtScanBarcode.Clear();
        TxtScanBarcode.Focus();
        UpdateSummary();
    }

    private void BtnIncQty_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement el && el.Tag is ImportScanItem item)
        {
            item.ScannedQty++;
            UpdateSummary();
        }
    }

    private void BtnDecQty_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement el && el.Tag is ImportScanItem item && item.ScannedQty > 1)
        {
            item.ScannedQty--;
            UpdateSummary();
        }
    }

    private void BtnRemoveRow_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement el && el.Tag is ImportScanItem item)
        {
            _items.Remove(item);
            UpdateSummary();
        }
    }

    private void BtnClearList_Click(object sender, RoutedEventArgs e)
    {
        if (!_items.Any()) return;
        if (MessageBox.Show("Xóa toàn bộ danh sách đang quét?", "Xác nhận", MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
        {
            _items.Clear();
            UpdateSummary();
        }
    }

    private void DgvImportItems_CellEditEnding(object sender, DataGridCellEditEndingEventArgs e)
    {
        if (e.EditAction == DataGridEditAction.Commit)
            Dispatcher.InvokeAsync(() =>
            {
                UpdateSummary();
            }, System.Windows.Threading.DispatcherPriority.Background);
    }

    private void UpdateSummary()
    {
        TxtSummaryCount.Text = $"Tổng mặt hàng: {_items.Count} SKU • Tổng số lượng: {_items.Sum(x => x.ScannedQty)}";
        TxtSummaryValue.Text = $"Tổng giá trị nhập: {_items.Sum(x => x.LineTotal):N0} đ";
    }

    private async void BtnConfirmImport_Click(object sender, RoutedEventArgs e)
    {
        if (_isSubmitting || !AuthService.CanManage) return;
        if (CbSupplier.SelectedItem is not SupplierOption supplier)
        {
            TxtStatus.Text = "Vui lòng chọn nhà cung cấp.";
            return;
        }
        if (!_items.Any())
        {
            MessageBox.Show("Chưa có sản phẩm nào trong danh sách nhập kho.", "Thông báo", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        if (!DgvImportItems.CommitEdit(DataGridEditingUnit.Cell, true)
            || !DgvImportItems.CommitEdit(DataGridEditingUnit.Row, true)
            || _items.Any(item => item.CostPrice <= 0 || item.ScannedQty <= 0))
        {
            TxtStatus.Text = "Vui lòng nhập giá và số lượng dương cho tất cả sản phẩm.";
            return;
        }

        _isSubmitting = true;
        BtnConfirmImport.IsEnabled = false;
        TxtStatus.Text = "Đang gửi phiếu nhập kho lên máy chủ...";
        TxtStatus.Foreground = (Brush)FindResource("Primary600Brush");

        try
        {
            string note = TxtImportNote.Text?.Trim() ?? "Nhập hàng tại quầy";
            var (success, message, receiptId) = await _apiService.SubmitImportItemsAsync(supplier.SupplierId, note, _items.ToList());
            if (!success)
            {
                if (receiptId > 0)
                    message += $" Kiểm tra phiếu #{receiptId} trong Phiếu nhập gần đây trước khi gửi lại.";
                TxtStatus.Text = message;
                TxtStatus.Foreground = (Brush)FindResource("DangerBrush");
                MessageBox.Show($"Không thể xác nhận nhập kho:\n{message}", "Lỗi nhập kho", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            TxtStatus.Text = message;
            TxtStatus.Foreground = (Brush)FindResource("SuccessBrush");
            MessageBox.Show(message, "Nhập kho thành công", MessageBoxButton.OK, MessageBoxImage.Information);
            _items.Clear();
            UpdateSummary();
        }
        finally
        {
            _isSubmitting = false;
            BtnConfirmImport.IsEnabled = true;
        }
    }

    private async void BtnReceipts_Click(object sender, RoutedEventArgs e)
    {
        BtnReceipts.IsEnabled = false;
        try
        {
            var (success, message, receipts) = await _apiService.GetImportReceiptsAsync();
            if (!success)
            {
                MessageBox.Show(message);
                return;
            }

            foreach (var receipt in receipts)
            {
                receipt.Status = receipt.Status switch
                {
                    "1" or "Draft" => "Nháp",
                    "2" or "Confirmed" => "Đã xác nhận",
                    "3" or "Cancelled" => "Đã hủy",
                    _ => receipt.Status
                };
            }

            var dialog = new Windows.AdminDataWindow(this, "20 phiếu nhập gần đây", receipts,
                ("Mã phiếu", "ReceiptCode", true, null), ("Nhà cung cấp", "SupplierName", false, null),
                ("Ngày nhập", "CreatedAt", true, "dd/MM/yyyy HH:mm"), ("Trạng thái", "Status", true, null));
            dialog.AddAction("Xem chi tiết", async (button, _) =>
            {
                if (dialog.Table.SelectedItem is not ImportReceiptSummary receipt)
                {
                    MessageBox.Show(dialog, "Chọn một phiếu nhập.");
                    return;
                }

                var action = (Button)button;
                action.IsEnabled = false;
                try
                {
                    var (data, error) = await _apiService.GetImportDetailsAsync(receipt.ImportReceiptId);
                    if (data is null)
                    {
                        MessageBox.Show(dialog, error);
                        return;
                    }

                    var details = new Windows.AdminDataWindow(dialog, "Chi tiết · " + receipt.ReceiptCode, data.ImportDetailsItems,
                        ("Sản phẩm", "ProductName", false, null), ("Số lượng", "Quantity", true, null),
                        ("Giá nhập", "CostPrice", true, "{0:N0} đ"), ("Hạn dùng", "ExpiryDate", true, "dd/MM/yyyy"),
                        ("Thành tiền", "SubTotal", true, "{0:N0} đ"));
                    if (receipt.Status == "Nháp")
                    {
                        details.AddAction("Xác nhận nhập", async (_, _) => await ChangeDraftAsync(details, dialog, receipt, true));
                        details.AddAction("Hủy phiếu nháp", async (_, _) => await ChangeDraftAsync(details, dialog, receipt, false));
                    }
                    details.ShowDialog();
                }
                finally
                {
                    action.IsEnabled = true;
                }
            });
            dialog.ShowDialog();
        }
        finally
        {
            BtnReceipts.IsEnabled = true;
        }
    }

    private async Task ChangeDraftAsync(Window details, Window list, ImportReceiptSummary receipt, bool confirm)
    {
        var action = confirm ? "Xác nhận nhập" : "Hủy phiếu nháp";
        if (MessageBox.Show(details, $"{action} {receipt.ReceiptCode}? Hãy kiểm tra các dòng hàng trên phiếu trước khi tiếp tục.", action, MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
            return;

        details.IsEnabled = false;
        var (success, message) = await _apiService.ChangeDraftReceiptAsync(receipt.ImportReceiptId, confirm);
        details.IsEnabled = true;
        if (!success)
        {
            MessageBox.Show(details, message);
            return;
        }

        MessageBox.Show(details, $"{action} thành công.");
        details.Close();
        list.Close();
    }
}
