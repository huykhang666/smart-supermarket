using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Wpf.Ui.Controls;

namespace SmartSupermarket.POS.Views.Windows;

public partial class CreateStockAuditDialog : FluentWindow
{
    public string SelectedZone { get; private set; } = "Toàn bộ cửa hàng";
    public string Notes { get; private set; } = string.Empty;

    public CreateStockAuditDialog()
    {
        InitializeComponent();
    }

    private void BtnCreate_Click(object sender, RoutedEventArgs e)
    {
        SelectedZone = (CbZone.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "Toàn bộ cửa hàng";
        Notes = TxtNotes.Text?.Trim() ?? string.Empty;
        DialogResult = true;
        Close();
    }

    private void BtnCancel_Click(object sender, RoutedEventArgs e) { DialogResult = false; Close(); }
    private void TitleBar_MouseDown(object sender, MouseButtonEventArgs e) { if (e.ChangedButton == MouseButton.Left) DragMove(); }
}
