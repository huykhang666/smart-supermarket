using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using SmartSupermarket.POS.Services;

namespace SmartSupermarket.POS.Views.Pages;

public partial class DashboardPage : Page
{
    private class TopProductRow
    {
        public string Rank { get; set; } = string.Empty;
        public string ProductName { get; set; } = string.Empty;
        public string QtyText { get; set; } = string.Empty;
        public string RevenueText { get; set; } = string.Empty;
    }

    private static readonly string[] DefaultChecklistTasks =
    {
        "Kiểm tra quầy thu ngân & cuộn giấy in nhiệt K80",
        "Đếm & xác nhận số tiền mặt đầu ca",
        "Quét kiểm đếm đơn hàng nhập nếu có",
        "Kiểm tra hạn sử dụng các sản phẩm trên kệ",
        "Kiểm kê tồn thực tế kệ hàng phân công",
        "Chốt kết ca & in biên bản bàn giao tiền mặt"
    };

    private readonly ApiService _apiService = new();

    public DashboardPage()
    {
        InitializeComponent();
        Loaded += async (s, e) => await LoadDashboardDataAsync();
    }

    private bool IsStaffRole()
    {
        var role = AuthService.CurrentUser.Role ?? "Staff";
        return !role.Equals("Admin", StringComparison.OrdinalIgnoreCase);
    }

    private void BuildStaffChecklist()
    {
        PnlStaffChecklist.Children.Clear();
        foreach (var task in DefaultChecklistTasks)
        {
            bool isChecked = PosSessionState.StaffChecklist.TryGetValue(task, out bool saved) && saved;
            var chk = new CheckBox
            {
                Content = task,
                IsChecked = isChecked,
                FontSize = 13,
                Margin = new Thickness(0, 0, 0, 10),
                Cursor = System.Windows.Input.Cursors.Hand
            };
            chk.SetResourceReference(ForegroundProperty, "TextPrimaryBrush");
            chk.Checked += (s, e) => PosSessionState.StaffChecklist[task] = true;
            chk.Unchecked += (s, e) => PosSessionState.StaffChecklist[task] = false;
            PnlStaffChecklist.Children.Add(chk);
        }
    }

    private async Task LoadDashboardDataAsync()
    {
        try
        {
            bool isStaff = IsStaffRole();
            PnlStaffSection.Visibility = isStaff ? Visibility.Visible : Visibility.Collapsed;

            if (isStaff)
            {
                var shiftScope = $"Phạm vi: Hôm nay ({DateTime.Today:dd/MM/yyyy})";
                TxtDashboardTitle.Text = "Bảng Điều Khiển Nhân Viên Quầy POS";
                TxtDashboardSubtitle.Text = $"{shiftScope} • Thu ngân: {AuthService.CurrentUser.FullName}";
                TxtKpi3Title.Text = "SỐ MÓN BÁN (HÔM NAY)";
                TxtKpi3Sub.Text = "● Tổng số lượng xuất quầy";
                BuildStaffChecklist();
            }

            var summary = await _apiService.GetDashboardSummaryAsync();
            if (summary != null)
            {
                TxtTodayRevenue.Text = summary.Value.TodayRevenue;
                TxtTodayOrders.Text = summary.Value.TodayOrders;
                if (!isStaff) TxtTotalCustomers.Text = summary.Value.TotalCustomers;
                TxtWarningCount.Text = summary.Value.WarningCount;

                if (!string.IsNullOrWhiteSpace(summary.Value.AiAnalysis))
                {
                    TxtAiAnalysis.Text = summary.Value.AiAnalysis;
                    BorderAiCard.Visibility = Visibility.Visible;
                }
                else
                {
                    BorderAiCard.Visibility = Visibility.Collapsed;
                }
            }

            var (ordersLoaded, ordersError, orders) = await _apiService.GetOrdersAsync(isStaff ? AuthService.CurrentUser.UserId : null);
            if (!ordersLoaded)
            {
                DgvRecentOrders.ItemsSource = null;
                DgvTopProducts.ItemsSource = null;
                TxtDashboardSubtitle.Text = ordersError;
                return;
            }
            DgvRecentOrders.ItemsSource = orders.Take(15).ToList();

            var todayOrders = orders.Where(o => o.OrderDate.Date == DateTime.Today && o.Status != "Đã hủy").ToList();
            if (isStaff)
            {
                int totalItemsSold = todayOrders.SelectMany(o => o.Items).Sum(i => i.Quantity);
                TxtTotalCustomers.Text = $"{totalItemsSold:N0} món";

                var topProducts = todayOrders
                    .SelectMany(o => o.Items)
                    .GroupBy(i => i.ProductName)
                    .Select(g => new
                    {
                        Name = g.Key,
                        Qty = g.Sum(x => x.Quantity),
                        Rev = g.Sum(x => x.TotalAmount)
                    })
                    .OrderByDescending(x => x.Qty)
                    .Take(10)
                    .Select((x, idx) => new TopProductRow
                    {
                        Rank = $"#{idx + 1}",
                        ProductName = x.Name,
                        QtyText = $"{x.Qty} món",
                        RevenueText = $"{x.Rev:N0} đ"
                    })
                    .ToList();

                DgvTopProducts.ItemsSource = topProducts;
            }

            if (isStaff || summary == null)
            {
                decimal totalRev = todayOrders.Sum(o => o.FinalAmount);
                TxtTodayRevenue.Text = $"{totalRev:N0} đ";
                TxtTodayOrders.Text = $"{todayOrders.Count} đơn";
            }
        }
        catch (Exception ex)
        {
            TxtDashboardSubtitle.Text = $"Không tải được bảng điều khiển: {ex.Message}";
        }
    }

    private async void BtnRefresh_Click(object sender, RoutedEventArgs e) => await LoadDashboardDataAsync();
}
