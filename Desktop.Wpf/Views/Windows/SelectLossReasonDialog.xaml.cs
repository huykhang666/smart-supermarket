using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Wpf.Ui.Controls;

namespace SmartSupermarket.POS.Views.Windows;

public partial class SelectLossReasonDialog : FluentWindow
{
    public string SelectedReason { get; private set; } = string.Empty;
    public string Notes { get; private set; } = string.Empty;

    public SelectLossReasonDialog(string productName, int variance)
    {
        InitializeComponent();
        TxtProductInfo.Text = $"{productName} (Chênh lệch: {(variance > 0 ? $"+{variance}" : variance.ToString())})";
    }

    private void BtnSave_Click(object sender, RoutedEventArgs e)
    {
        SelectedReason = (CbReason.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "Khác";
        Notes = TxtNotes.Text?.Trim() ?? string.Empty;
        DialogResult = true;
        Close();
    }

    private void BtnCancel_Click(object sender, RoutedEventArgs e) { DialogResult = false; Close(); }
    private void TitleBar_MouseDown(object sender, MouseButtonEventArgs e) { if (e.ChangedButton == MouseButton.Left) DragMove(); }
}
