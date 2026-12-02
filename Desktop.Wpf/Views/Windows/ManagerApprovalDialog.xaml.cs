using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using SmartSupermarket.POS.Services;
using Wpf.Ui.Controls;

namespace SmartSupermarket.POS.Views.Windows;

public partial class ManagerApprovalDialog : FluentWindow
{
    private readonly ApiService _apiService = new();
    private string _pin = string.Empty;
    private bool _isVerifying = false;

    public bool IsApproved { get; private set; }
    public string SelectedReason { get; private set; } = string.Empty;
    public string Note { get; private set; } = string.Empty;
    public string ManagerPin { get; private set; } = string.Empty;

    public ManagerApprovalDialog(string actionTitle, string actionDetails)
    {
        InitializeComponent();
        TxtActionTitle.Text = actionTitle;
        TxtActionDetails.Text = actionDetails;
        UpdatePinDisplay();
    }

    private void UpdatePinDisplay()
    {
        var digits = new[] { PinDigit0, PinDigit1, PinDigit2, PinDigit3, PinDigit4, PinDigit5 };
        for (int i = 0; i < 6; i++)
        {
            digits[i].Text = i < _pin.Length ? "●" : "";
        }
    }

    private void AppendDigit(string digit)
    {
        if (_isVerifying || _pin.Length >= 6) return;
        _pin += digit;
        UpdatePinDisplay();
    }

    private void BtnNum_Click(object sender, RoutedEventArgs e)
    {
        if (sender is System.Windows.Controls.Button btn && btn.Tag is string d)
            AppendDigit(d);
    }

    private void BtnBackspace_Click(object sender, RoutedEventArgs e)
    {
        if (_isVerifying || _pin.Length == 0) return;
        _pin = _pin[..^1];
        UpdatePinDisplay();
    }

    private void BtnClearPin_Click(object sender, RoutedEventArgs e)
    {
        if (_isVerifying) return;
        _pin = string.Empty;
        UpdatePinDisplay();
        TxtStatus.Text = "Trạng thái: Đang chờ nhập PIN quản lý";
        TxtStatus.Foreground = (Brush)FindResource("TextSecondaryBrush");
    }

    private async void BtnApprove_Click(object sender, RoutedEventArgs e)
    {
        if (_isVerifying) return;
        if (_pin.Length < 4)
        {
            TxtStatus.Text = "Vui lòng nhập đầy đủ mã PIN quản lý (tối thiểu 4 số).";
            TxtStatus.Foreground = (Brush)FindResource("WarningBrush");
            return;
        }

        _isVerifying = true;
        BtnApprove.IsEnabled = false;
        BtnApprove.Content = "Đang xác thực...";
        TxtStatus.Text = "Đang kiểm tra mã PIN với máy chủ...";
        TxtStatus.Foreground = (Brush)FindResource("Primary600Brush");

        try
        {
            var (isValid, message) = await _apiService.VerifyManagerPinAsync(_pin);
            if (isValid)
            {
                IsApproved = true;
                SelectedReason = (CbReason.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "Khách hàng đổi ý";
                Note = TxtNote.Text?.Trim() ?? string.Empty;
                ManagerPin = _pin;

                TxtStatus.Text = "Đã duyệt ✓";
                TxtStatus.Foreground = (Brush)FindResource("SuccessBrush");
                DialogResult = true;
                Close();
            }
            else
            {
                _pin = string.Empty;
                UpdatePinDisplay();
                TxtStatus.Text = $"Từ chối / Sai PIN: {message}";
                TxtStatus.Foreground = (Brush)FindResource("DangerBrush");
            }
        }
        finally
        {
            _isVerifying = false;
            BtnApprove.IsEnabled = true;
            BtnApprove.Content = "Xác nhận duyệt";
        }
    }

    private void BtnCancel_Click(object sender, RoutedEventArgs e)
    {
        IsApproved = false;
        DialogResult = false;
        Close();
    }

    private void TitleBar_MouseDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ChangedButton == MouseButton.Left) DragMove();
    }

    private void Window_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape)
        {
            BtnCancel_Click(sender, e);
            e.Handled = true;
            return;
        }

        // Ignore numeric shortcuts if user is typing in Note box
        if (Keyboard.FocusedElement == TxtNote) return;

        if (e.Key >= Key.D0 && e.Key <= Key.D9)
        {
            AppendDigit(((int)(e.Key - Key.D0)).ToString());
            e.Handled = true;
        }
        else if (e.Key >= Key.NumPad0 && e.Key <= Key.NumPad9)
        {
            AppendDigit(((int)(e.Key - Key.NumPad0)).ToString());
            e.Handled = true;
        }
        else if (e.Key == Key.Back)
        {
            BtnBackspace_Click(sender, e);
            e.Handled = true;
        }
        else if (e.Key == Key.Enter)
        {
            BtnApprove_Click(sender, e);
            e.Handled = true;
        }
    }
}
