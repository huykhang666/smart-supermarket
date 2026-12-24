using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Microsoft.Win32;
using SmartSupermarket.POS.Models;
using SmartSupermarket.POS.Services;
using SmartSupermarket.POS.Views.Windows;

namespace SmartSupermarket.POS.Views.Pages;

public partial class StockAuditPage : Page
{
    private readonly ApiService _apiService = new();
    private StockAuditSummary? _currentAudit;
    private List<StockAuditDetailRow> _details = new();

    public StockAuditPage()
    {
        InitializeComponent();
        Loaded += async (s, e) => await LoadLatestAuditAsync();
    }

    private async Task LoadLatestAuditAsync()
    {
        TxtStatusMessage.Text = "Đang tải phiên kiểm kê...";
        var (success, message, list) = await _apiService.GetStockAuditsAsync();
        if (!success)
        {
            TxtStatusMessage.Text = message;
            TxtStatusMessage.Foreground = (Brush)FindResource("DangerBrush");
            return;
        }

        if (list.Any())
        {
            var latest = list.FirstOrDefault(x => x.Status == "Draft") ?? list.First();
            await LoadAuditDetailAsync(latest.AuditId);
        }
        else
        {
            TxtStatusMessage.Text = "Chưa có phiên kiểm kê nào. Bấm \"Phiên mới\" để bắt đầu.";
            TxtStatusMessage.Foreground = (Brush)FindResource("TextSecondaryBrush");
        }
    }

    private async Task LoadAuditDetailAsync(Guid auditId)
    {
        var (success, message, audit, details) = await _apiService.GetStockAuditByIdAsync(auditId);
        if (!success || audit == null)
        {
            TxtStatusMessage.Text = message;
            TxtStatusMessage.Foreground = (Brush)FindResource("DangerBrush");
            return;
        }

        BindAuditState(audit, details);
        TxtStatusMessage.Text = "Đã tải dữ liệu phiên kiểm kê.";
        TxtStatusMessage.Foreground = (Brush)FindResource("SuccessBrush");
    }

    private void BindAuditState(StockAuditSummary audit, List<StockAuditDetailRow> details)
    {
        _currentAudit = audit;
        _details = details;
        DgvAuditDetails.ItemsSource = null;
        DgvAuditDetails.ItemsSource = _details;

        TxtAuditHeaderMeta.Text = $"Phiên: {audit.AuditCode} • Khu vực: {audit.Zone} • Người tạo: {audit.CreatedBy}";
        TxtAuditStatus.Text = audit.Status;
        TxtTotalSku.Text = _details.Count.ToString();
        TxtDiffSku.Text = _details.Count(d => d.Variance != 0).ToString();
        TxtLossAmount.Text = $"{_details.Sum(d => d.LossValue):N0} đ";

        bool isDraft = string.Equals(audit.Status, "Draft", StringComparison.OrdinalIgnoreCase);
        bool isCompleted = string.Equals(audit.Status, "Completed", StringComparison.OrdinalIgnoreCase);

        BtnCompleteAudit.IsEnabled = AuthService.CanManage && isDraft;
        BtnReconcileAudit.IsEnabled = AuthService.CanManage && (isDraft || isCompleted);
    }

    private async void BtnNewAudit_Click(object sender, RoutedEventArgs e)
    {
        var dlg = new CreateStockAuditDialog { Owner = Window.GetWindow(this) };
        if (dlg.ShowDialog() != true) return;

        TxtStatusMessage.Text = "Đang tạo phiên kiểm kê mới...";
        var (success, message, audit, details) = await _apiService.CreateStockAuditAsync(dlg.SelectedZone, dlg.Notes);
        if (!success || audit == null)
        {
            TxtStatusMessage.Text = message;
            TxtStatusMessage.Foreground = (Brush)FindResource("DangerBrush");
            MessageBox.Show(message, "Lỗi tạo phiên kiểm kê", MessageBoxButton.OK, MessageBoxImage.Error);
            return;
        }

        BindAuditState(audit, details);
        TxtStatusMessage.Text = message;
        TxtStatusMessage.Foreground = (Brush)FindResource("SuccessBrush");
        TxtBarcodeScan.Focus();
    }

    private async void BtnHistory_Click(object sender, RoutedEventArgs e)
    {
        var dlg = new AuditHistoryDialog { Owner = Window.GetWindow(this) };
        if (dlg.ShowDialog() == true && dlg.SelectedAudit != null)
        {
            await LoadAuditDetailAsync(dlg.SelectedAudit.AuditId);
        }
    }

    private async void TxtBarcodeScan_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
        {
            await SaveScanAsync();
            e.Handled = true;
        }
    }

    private async void BtnSaveScan_Click(object sender, RoutedEventArgs e) => await SaveScanAsync();

    private async Task SaveScanAsync()
    {
        if (_currentAudit == null)
        {
            MessageBox.Show("Vui lòng tạo hoặc mở một phiên kiểm kê trước.", "Chưa có phiên", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        string barcode = TxtBarcodeScan.Text?.Trim() ?? "";
        if (string.IsNullOrEmpty(barcode)) return;

        if (!int.TryParse(TxtActualQty.Text?.Trim(), out int actualQty) || actualQty < 0)
        {
            MessageBox.Show("Số lượng thực đếm không hợp lệ.", "Thông báo", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        TxtStatusMessage.Text = $"Đang lưu kiểm đếm mã {barcode}...";
        var (success, message, audit, details) = await _apiService.SaveAuditDetailAsync(_currentAudit.AuditId, barcode, actualQty, null);
        if (!success || audit == null)
        {
            TxtStatusMessage.Text = message;
            TxtStatusMessage.Foreground = (Brush)FindResource("DangerBrush");
            MessageBox.Show(message, "Lỗi lưu kiểm kê", MessageBoxButton.OK, MessageBoxImage.Error);
            return;
        }

        BindAuditState(audit, details);
        TxtStatusMessage.Text = message;
        TxtStatusMessage.Foreground = (Brush)FindResource("SuccessBrush");
        TxtBarcodeScan.Clear();
        TxtBarcodeScan.Focus();
    }

    private async void BtnLossReason_Click(object sender, RoutedEventArgs e)
    {
        if (_currentAudit == null || DgvAuditDetails.SelectedItem is not StockAuditDetailRow row)
        {
            MessageBox.Show("Vui lòng chọn một dòng sản phẩm trong bảng kiểm kê.", "Thông báo", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        var dlg = new SelectLossReasonDialog(row.ProductName, row.Variance) { Owner = Window.GetWindow(this) };
        if (dlg.ShowDialog() != true) return;

        var (success, message, audit, details) = await _apiService.SaveAuditDetailAsync(
            _currentAudit.AuditId, row.Barcode, row.ActualQty, dlg.SelectedReason, dlg.Notes);

        if (!success || audit == null)
        {
            MessageBox.Show(message, "Lỗi cập nhật lý do", MessageBoxButton.OK, MessageBoxImage.Error);
            return;
        }

        BindAuditState(audit, details);
        TxtStatusMessage.Text = "Đã lưu lý do chênh lệch.";
    }

    private async void BtnDeleteDetail_Click(object sender, RoutedEventArgs e)
    {
        if (_currentAudit == null || DgvAuditDetails.SelectedItem is not StockAuditDetailRow row)
        {
            MessageBox.Show("Vui lòng chọn dòng cần xóa.", "Thông báo", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        if (MessageBox.Show($"Xóa dòng kiểm kê [{row.ProductName}]?", "Xác nhận xóa", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
            return;

        var (success, message, audit, details) = await _apiService.DeleteAuditDetailAsync(_currentAudit.AuditId, row.Barcode);
        if (!success || audit == null)
        {
            MessageBox.Show(message, "Lỗi xóa dòng", MessageBoxButton.OK, MessageBoxImage.Error);
            return;
        }

        BindAuditState(audit, details);
        TxtStatusMessage.Text = message;
    }

    private async void BtnCompleteAudit_Click(object sender, RoutedEventArgs e)
    {
        if (_currentAudit == null) return;
        var (success, message, audit, details) = await _apiService.CompleteStockAuditAsync(_currentAudit.AuditId);
        if (!success || audit == null)
        {
            MessageBox.Show(message, "Lỗi hoàn tất kiểm kê", MessageBoxButton.OK, MessageBoxImage.Error);
            return;
        }

        BindAuditState(audit, details);
        TxtStatusMessage.Text = message;
        MessageBox.Show(message, "Hoàn tất", MessageBoxButton.OK, MessageBoxImage.Information);
    }

    private async void BtnReconcileAudit_Click(object sender, RoutedEventArgs e)
    {
        if (_currentAudit == null) return;
        if (MessageBox.Show("Xác nhận đối soát & cân bằng tồn kho hệ thống theo số lượng thực đếm?", "Đối soát kho", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
            return;

        var (success, message, audit, details) = await _apiService.ReconcileStockAuditAsync(_currentAudit.AuditId);
        if (!success || audit == null)
        {
            MessageBox.Show(message, "Lỗi đối soát", MessageBoxButton.OK, MessageBoxImage.Error);
            return;
        }

        BindAuditState(audit, details);
        TxtStatusMessage.Text = message;
        MessageBox.Show(message, "Đối soát thành công", MessageBoxButton.OK, MessageBoxImage.Information);
    }

    private void BtnExportCsv_Click(object sender, RoutedEventArgs e)
    {
        if (!_details.Any())
        {
            MessageBox.Show("Không có dữ liệu kiểm kê để xuất.", "Thông báo", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        var dlg = new SaveFileDialog
        {
            Filter = "CSV File (*.csv)|*.csv",
            FileName = $"KiemKe_{_currentAudit?.AuditCode ?? "Session"}_{DateTime.Now:yyyyMMdd_HHmm}.csv"
        };

        if (dlg.ShowDialog() == true)
        {
            var sb = new StringBuilder();
            sb.AppendLine("Mã Vạch,Tên Sản Phẩm,Tồn Hệ Thống,Thực Đếm,Chênh Lệch,Giá Trị Lệch,Lý Do");
            foreach (var d in _details)
                sb.AppendLine($"\"{d.Barcode}\",\"{d.ProductName}\",\"{d.SystemQty}\",\"{d.ActualQty}\",\"{d.Variance}\",\"{d.LossValue}\",\"{d.LossReason}\"");
            File.WriteAllText(dlg.FileName, sb.ToString(), new UTF8Encoding(true));
            MessageBox.Show($"Đã xuất báo cáo kiểm kê ra file:\n{dlg.FileName}", "Xuất CSV", MessageBoxButton.OK, MessageBoxImage.Information);
        }
    }
}
