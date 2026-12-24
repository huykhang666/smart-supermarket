using System;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Effects;
using SmartSupermarket.POS.Services;
using Wpf.Ui.Controls;

namespace SmartSupermarket.POS.Views.Windows;

public partial class LoginWindow : FluentWindow
{
    private readonly AuthService _authService = new();

    private readonly SolidColorBrush _defaultBorderBrush = new((Color)ColorConverter.ConvertFromString("#334155"));
    private readonly SolidColorBrush _activeBorderBrush = new((Color)ColorConverter.ConvertFromString("#38BDF8"));
    private readonly SolidColorBrush _defaultBgBrush = new((Color)ColorConverter.ConvertFromString("#251E293B"));
    private readonly SolidColorBrush _activeBgBrush = new((Color)ColorConverter.ConvertFromString("#351E293B"));


    private void SetLoginStatus(string message, Brush? brush = null)
    {
        if (TxtLoginStatus == null) return;
        TxtLoginStatus.Text = message;
        TxtLoginStatus.Visibility = string.IsNullOrWhiteSpace(message) ? Visibility.Collapsed : Visibility.Visible;
        if (brush != null)
        {
            TxtLoginStatus.Foreground = brush;
        }
    }

    public LoginWindow()
    {
        InitializeComponent();
    }

    private void TitleBar_MouseDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ChangedButton == MouseButton.Left)
        {
            this.DragMove();
        }
    }

    private void BtnMinimize_Click(object sender, RoutedEventArgs e)
    {
        this.WindowState = WindowState.Minimized;
    }

    private void BtnMaximize_Click(object sender, RoutedEventArgs e)
    {
        this.WindowState = this.WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
    }

    private void BtnClose_Click(object sender, RoutedEventArgs e)
    {
        this.Close();
    }

    // Dynamic Focus Effects for input fields
    private void InputBox_GotFocus(object sender, RoutedEventArgs e)
    {
        if (BorderUsername != null)
        {
            BorderUsername.BorderBrush = _activeBorderBrush;
            BorderUsername.Background = _activeBgBrush;
            BorderUsername.Effect = new DropShadowEffect
            {
                Color = (Color)ColorConverter.ConvertFromString("#0284C7"),
                BlurRadius = 12,
                ShadowDepth = 0,
                Opacity = 0.4
            };
        }
    }

    private void InputBox_LostFocus(object sender, RoutedEventArgs e)
    {
        if (BorderUsername != null)
        {
            BorderUsername.BorderBrush = _defaultBorderBrush;
            BorderUsername.Background = _defaultBgBrush;
            BorderUsername.Effect = null;
        }
    }

    private void PasswordBox_GotFocus(object sender, RoutedEventArgs e)
    {
        if (BorderPassword != null)
        {
            BorderPassword.BorderBrush = _activeBorderBrush;
            BorderPassword.Background = _activeBgBrush;
            BorderPassword.Effect = new DropShadowEffect
            {
                Color = (Color)ColorConverter.ConvertFromString("#0284C7"),
                BlurRadius = 12,
                ShadowDepth = 0,
                Opacity = 0.4
            };
        }
    }

    private void PasswordBox_LostFocus(object sender, RoutedEventArgs e)
    {
        if (BorderPassword != null)
        {
            BorderPassword.BorderBrush = _defaultBorderBrush;
            BorderPassword.Background = _defaultBgBrush;
            BorderPassword.Effect = null;
        }
    }

    private void TxtUsername_TextChanged(object sender, TextChangedEventArgs e)
    {
        if (PlaceholderUsername != null)
        {
            PlaceholderUsername.Visibility = string.IsNullOrEmpty(TxtUsername.Text)
                ? Visibility.Visible
                : Visibility.Collapsed;
        }
    }

    private void TxtPassword_PasswordChanged(object sender, RoutedEventArgs e)
    {
        if (PlaceholderPassword != null)
        {
            PlaceholderPassword.Visibility = string.IsNullOrEmpty(TxtPassword.Password)
                ? Visibility.Visible
                : Visibility.Collapsed;
        }
    }

    private void LinkForgotPassword_Click(object sender, MouseButtonEventArgs e)
    {
        System.Windows.MessageBox.Show(
            "Vui lòng liên hệ Quản trị viên hệ thống (IT Admin) qua nội bộ để đặt lại mật khẩu trạm POS.",
            "Quên mật khẩu",
            System.Windows.MessageBoxButton.OK,
            MessageBoxImage.Information);
    }

    private void LinkNeedHelp_Click(object sender, MouseButtonEventArgs e)
    {
        System.Windows.MessageBox.Show(
            "Smart Supermarket POS Workstation v2.0\n" +
            "Hỗ trợ kỹ thuật: support@smartsupermarket.local\n" +
            "Liên hệ quản trị viên để được cấp tài khoản.",
            "Trợ giúp hệ thống",
            System.Windows.MessageBoxButton.OK,
            MessageBoxImage.Information);
    }

    // ─── BƯỚC 1: XÁC THỰC TÀI KHOẢN & MẬT KHẨU ───
    private async void BtnLogin_Click(object sender, RoutedEventArgs e)
    {
        string username = TxtUsername.Text?.Trim() ?? "";
        string password = TxtPassword.Password ?? "";

        if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
        {
            SetLoginStatus("Vui lòng nhập đầy đủ Tên đăng nhập và Mật khẩu.", System.Windows.Media.Brushes.OrangeRed);
            return;
        }

        BtnLogin.IsEnabled = false;
        SetLoginStatus("Đang kiểm tra tài khoản...", System.Windows.Media.Brushes.LightSkyBlue);

        try
        {
            var result = await _authService.LoginAsync(username, password);
            if (!result.Success)
            {
                SetLoginStatus(result.Message, System.Windows.Media.Brushes.Salmon);
                return;
            }

            Window mainWindow = AuthService.CanManage ? new AdminMainWindow() : new EmployeeMainWindow();
            Application.Current.MainWindow = mainWindow;
            mainWindow.Show();
            Close();
        }
        finally
        {
            BtnLogin.IsEnabled = true;
        }
    }

    private void Window_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter && BtnLogin.IsEnabled)
        {
            e.Handled = true;
            BtnLogin_Click(sender, e);
        }
    }
}
