using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using SmartSupermarket.POS.Services;
using Wpf.Ui.Controls;

namespace SmartSupermarket.POS.Views.Windows;

public partial class CreateStaffDialog : FluentWindow
{
    private readonly ApiService _apiService = new();
    private bool _isSubmitting = false;

    public CreateStaffDialog()
    {
        InitializeComponent();
        TxtFullName.Focus();
    }

    private async void BtnSubmit_Click(object sender, RoutedEventArgs e)
    {
        if (_isSubmitting) return;

        string fullName = TxtFullName.Text?.Trim() ?? "";
        string username = TxtUsername.Text?.Trim() ?? "";
        string password = TxtPassword.Password ?? "";
        string phone = TxtPhone.Text?.Trim() ?? "";
        string email = TxtEmail.Text?.Trim() ?? "";
        int roleInt = int.TryParse((CbRole.SelectedItem as ComboBoxItem)?.Tag?.ToString(), out int r) ? r : 2;

        if (string.IsNullOrEmpty(fullName) || string.IsNullOrEmpty(username) || password.Length < 6)
        {
            TxtStatus.Text = "Vui lòng nhập Họ tên, Tên đăng nhập và Mật khẩu (tối thiểu 6 ký tự).";
            return;
        }

        _isSubmitting = true;
        BtnSubmit.IsEnabled = false;
        BtnSubmit.Content = "Đang tạo...";
        TxtStatus.Text = "Đang gửi yêu cầu tạo tài khoản lên máy chủ...";
        TxtStatus.Foreground = (Brush)FindResource("Primary600Brush");

        try
        {
            var (success, message) = await _apiService.CreateStaffAccountAsync(username, password, fullName, email, phone, roleInt);
            if (!success)
            {
                TxtStatus.Text = message;
                TxtStatus.Foreground = (Brush)FindResource("DangerBrush");
                return;
            }

            System.Windows.MessageBox.Show(message, "Cấp tài khoản thành công", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Information);
            DialogResult = true;
            Close();
        }
        finally
        {
            _isSubmitting = false;
            BtnSubmit.IsEnabled = true;
            BtnSubmit.Content = "Cấp tài khoản";
        }
    }

    private void BtnCancel_Click(object sender, RoutedEventArgs e) { DialogResult = false; Close(); }
    private void TitleBar_MouseDown(object sender, MouseButtonEventArgs e) { if (e.ChangedButton == MouseButton.Left) DragMove(); }
}
