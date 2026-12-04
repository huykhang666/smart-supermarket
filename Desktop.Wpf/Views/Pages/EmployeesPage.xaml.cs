using System;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using SmartSupermarket.POS.Models;
using SmartSupermarket.POS.Services;
using SmartSupermarket.POS.Views.Windows;

namespace SmartSupermarket.POS.Views.Pages;

public partial class EmployeesPage : Page
{
    private readonly ApiService _apiService = new();
    private int _currentTab = 0;

    public EmployeesPage()
    {
        InitializeComponent();
        Loaded += async (s, e) => await LoadAllAsync();
    }

    private async Task LoadAllAsync()
    {
        TxtStatus.Text = "Đang tải dữ liệu nhân viên, tài khoản và ca trực...";
        TxtStatus.Foreground = (Brush)FindResource("Primary600Brush");

        var empRes = await _apiService.GetEmployeesAndAttendanceAsync();
        DgvEmployees.ItemsSource = empRes.Employees;
        DgvAttendance.ItemsSource = empRes.Attendances;

        var userRes = await _apiService.GetAdminUsersAsync();
        DgvUsers.ItemsSource = userRes.Users;

        var wsRes = await _apiService.GetOnlineWorkstationsAsync();
        DgvWorkstations.ItemsSource = wsRes.Items;

        var shiftRes = await _apiService.GetShiftHistoryAsync();
        DgvShiftHistory.ItemsSource = shiftRes.Sessions;

        if (!userRes.Success)
        {
            TxtStatus.Text = $"Lưu ý (Tab Tài khoản): {userRes.Message}";
            TxtStatus.Foreground = (Brush)FindResource("DangerBrush");
        }
        else if (!empRes.Success)
        {
            TxtStatus.Text = empRes.Message;
            TxtStatus.Foreground = (Brush)FindResource("DangerBrush");
        }
        else
        {
            TxtStatus.Text = $"Đã tải {empRes.Employees.Count} nhân viên, {userRes.Users.Count} tài khoản hệ thống và {shiftRes.Sessions.Count} lịch sử ca.";
            TxtStatus.Foreground = (Brush)FindResource("SuccessBrush");
        }
    }

    private void BtnTab_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button btn || !int.TryParse(btn.Tag?.ToString(), out int tab)) return;
        _currentTab = tab;

        DgvEmployees.Visibility = tab == 0 ? Visibility.Visible : Visibility.Collapsed;
        DgvUsers.Visibility = tab == 1 ? Visibility.Visible : Visibility.Collapsed;
        PnlWorkstations.Visibility = tab == 2 ? Visibility.Visible : Visibility.Collapsed;
        DgvAttendance.Visibility = tab == 3 ? Visibility.Visible : Visibility.Collapsed;
        BtnLockUser.Visibility = tab == 1 ? Visibility.Visible : Visibility.Collapsed;

        BtnTabEmployees.Style = (Style)FindResource(tab == 0 ? "TechPrimaryBtn" : "TechSecondaryBtn");
        BtnTabUsers.Style = (Style)FindResource(tab == 1 ? "TechPrimaryBtn" : "TechSecondaryBtn");
        BtnTabWorkstations.Style = (Style)FindResource(tab == 2 ? "TechPrimaryBtn" : "TechSecondaryBtn");
        BtnTabAttendance.Style = (Style)FindResource(tab == 3 ? "TechPrimaryBtn" : "TechSecondaryBtn");
    }

    private async void BtnRefresh_Click(object sender, RoutedEventArgs e) => await LoadAllAsync();

    private async void BtnCreateStaff_Click(object sender, RoutedEventArgs e)
    {
        var dlg = new CreateStaffDialog { Owner = Window.GetWindow(this) };
        if (dlg.ShowDialog() == true)
        {
            await LoadAllAsync();
        }
    }

    private async void BtnLockUser_Click(object sender, RoutedEventArgs e)
    {
        if (DgvUsers.SelectedItem is not AdminUserAccountItem user)
        {
            MessageBox.Show("Vui lòng chọn một tài khoản trong bảng để khóa.", "Thông báo", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        if (MessageBox.Show($"Xác nhận khóa tài khoản [{user.Username}] ({user.FullName})?", "Khóa tài khoản", MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes)
            return;

        var (success, message) = await _apiService.LockAdminUserAsync(user.UserId);
        if (!success)
        {
            MessageBox.Show(message, "Lỗi khóa tài khoản", MessageBoxButton.OK, MessageBoxImage.Error);
            return;
        }

        await LoadAllAsync();
        MessageBox.Show(message, "Thành công", MessageBoxButton.OK, MessageBoxImage.Information);
    }
}
