using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using SmartSupermarket.POS.Models;
using SmartSupermarket.POS.Services;
using Wpf.Ui.Controls;

namespace SmartSupermarket.POS.Views.Windows;

public partial class AuditHistoryDialog : FluentWindow
{
    private readonly ApiService _apiService = new();
    public StockAuditSummary? SelectedAudit { get; private set; }

    public AuditHistoryDialog()
    {
        InitializeComponent();
        Loaded += async (s, e) => await LoadHistoryAsync();
    }

    private async Task LoadHistoryAsync()
    {
        TxtStatus.Text = "Đang tải lịch sử kiểm kê...";
        var (success, message, items) = await _apiService.GetStockAuditsAsync();
        DgvHistory.ItemsSource = items;
        TxtStatus.Text = success ? $"Tìm thấy {items.Count} phiên kiểm kê." : message;
    }

    private void SelectAndClose()
    {
        if (DgvHistory.SelectedItem is not StockAuditSummary audit) return;
        SelectedAudit = audit;
        DialogResult = true;
        Close();
    }

    private void BtnOpenSelected_Click(object sender, RoutedEventArgs e) => SelectAndClose();
    private void DgvHistory_MouseDoubleClick(object sender, MouseButtonEventArgs e) => SelectAndClose();
    private void BtnClose_Click(object sender, RoutedEventArgs e) { DialogResult = false; Close(); }
    private void TitleBar_MouseDown(object sender, MouseButtonEventArgs e) { if (e.ChangedButton == MouseButton.Left) DragMove(); }
}
