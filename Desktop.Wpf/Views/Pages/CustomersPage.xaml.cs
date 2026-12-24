using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using SmartSupermarket.POS.Models;
using SmartSupermarket.POS.Services;

namespace SmartSupermarket.POS.Views.Pages;

public partial class CustomersPage : Page
{
    private readonly ApiService _apiService = new();
    private List<CustomerItem> _customers = new();
    private CustomerItem? _selected;

    public CustomersPage()
    {
        InitializeComponent();
        Loaded += async (s, e) => await LoadCustomersAsync();
    }

    private async Task LoadCustomersAsync()
    {
        TxtStatus.Text = "Đang tải danh sách khách hàng...";
        TxtStatus.Foreground = (Brush)FindResource("Primary600Brush");

        var (success, message, items) = await _apiService.GetCustomersAsync();
        _customers = items;
        ApplyFilter();

        TxtStatus.Text = success ? $"Đã tải {_customers.Count} khách hàng thành viên." : message;
        TxtStatus.Foreground = (Brush)FindResource(success ? "SuccessBrush" : "DangerBrush");
    }

    private void ApplyFilter()
    {
        string q = TxtSearch.Text?.Trim().ToLowerInvariant() ?? "";
        DgvCustomers.ItemsSource = _customers.Where(c =>
            string.IsNullOrEmpty(q) ||
            c.FullName.ToLowerInvariant().Contains(q) ||
            c.PhoneNumber.Contains(q)).ToList();
    }

    private void TxtSearch_TextChanged(object sender, TextChangedEventArgs e) => ApplyFilter();

    private void DgvCustomers_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        _selected = DgvCustomers.SelectedItem as CustomerItem;
        if (_selected != null)
        {
            TxtSelectedCustomer.Text = $"{_selected.FullName} ({_selected.PhoneNumber}) • {_selected.LoyaltyPoints} điểm";
            BtnAddPoints.IsEnabled = true;
        }
        else
        {
            TxtSelectedCustomer.Text = "Chưa chọn khách hàng";
            BtnAddPoints.IsEnabled = false;
        }
    }

    private async void BtnCreateCustomer_Click(object sender, RoutedEventArgs e)
    {
        string name = TxtNewName.Text?.Trim() ?? "";
        string phone = TxtNewPhone.Text?.Trim() ?? "";
        if (string.IsNullOrEmpty(name) || string.IsNullOrEmpty(phone))
        {
            MessageBox.Show("Vui lòng nhập đầy đủ họ tên và số điện thoại.", "Thông báo", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        BtnCreateCustomer.IsEnabled = false;
        try
        {
            var (ok, msg) = await _apiService.CreateCustomerAsync(name, phone);
            if (!ok)
            {
                MessageBox.Show(msg, "Lỗi đăng ký khách hàng", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }
            TxtNewName.Clear();
            TxtNewPhone.Clear();
            await LoadCustomersAsync();
            MessageBox.Show(msg, "Thành công", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        finally
        {
            BtnCreateCustomer.IsEnabled = true;
        }
    }

    private async void BtnAddPoints_Click(object sender, RoutedEventArgs e)
    {
        if (_selected == null) return;
        if (!int.TryParse(TxtAddPoints.Text?.Trim(), out int pts) || pts <= 0)
        {
            MessageBox.Show("Số điểm cộng phải lớn hơn 0.", "Thông báo", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        var (ok, msg) = await _apiService.AddCustomerPointsAsync(_selected.CustomerId, pts, "Admin cộng điểm thủ công");
        if (!ok)
        {
            MessageBox.Show(msg, "Lỗi cộng điểm", MessageBoxButton.OK, MessageBoxImage.Error);
            return;
        }
        await LoadCustomersAsync();
        MessageBox.Show(msg, "Thành công", MessageBoxButton.OK, MessageBoxImage.Information);
    }

    private async void BtnRefresh_Click(object sender, RoutedEventArgs e) => await LoadCustomersAsync();

    private async void BtnPointHistory_Click(object sender, RoutedEventArgs e)
    {
        if (_selected is not CustomerItem customer)
        {
            MessageBox.Show("Chọn khách hàng để xem lịch sử điểm.");
            return;
        }

        var (data, error) = await _apiService.GetCustomerPointsAsync(customer.CustomerId);
        if (data is null)
        {
            MessageBox.Show(error);
            return;
        }

        new Windows.AdminDataWindow(this, "Lịch sử điểm · " + customer.FullName, data.Items,
            ("Thời gian", "CreatedAt", true, "dd/MM/yyyy HH:mm"), ("Mã đơn", "OrderId", true, null),
            ("Thay đổi điểm", "PointChange", true, "{0:+0;-0;0}")).ShowDialog();
    }

    private async void BtnOrderHistory_Click(object sender, RoutedEventArgs e)
    {
        if (_selected is not CustomerItem customer)
        {
            MessageBox.Show("Chọn khách hàng để xem lịch sử đơn.");
            return;
        }

        var (data, error) = await _apiService.GetCustomerOrdersAsync(customer.CustomerId);
        if (data is null)
        {
            MessageBox.Show(error);
            return;
        }

        new Windows.AdminDataWindow(this, "Lịch sử đơn · " + customer.FullName + " (tối đa 50 đơn)", data.Items,
            ("Mã đơn", "OrderId", true, null), ("Thời gian", "OrderDate", true, "dd/MM/yyyy HH:mm"),
            ("Tạm tính", "TotalAmount", true, "{0:N0} đ"), ("Giảm giá", "DiscountAmount", true, "{0:N0} đ"),
            ("Tổng tiền", "FinalAmount", true, "{0:N0} đ")).ShowDialog();
    }
}
