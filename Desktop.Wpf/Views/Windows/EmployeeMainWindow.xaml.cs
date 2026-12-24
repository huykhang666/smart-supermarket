using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using SmartSupermarket.POS.Models;
using SmartSupermarket.POS.Services;
using Wpf.Ui.Controls;

namespace SmartSupermarket.POS.Views.Windows;

public partial class EmployeeMainWindow : FluentWindow
{
    private readonly ApiService _apiService = new();
    private readonly DispatcherTimer _clockTimer = new() { Interval = TimeSpan.FromSeconds(1) };
    private readonly DispatcherTimer _statusTimer = new() { Interval = TimeSpan.FromSeconds(45) };
    private bool _isSidebarCollapsed = false;

    // Cache pages within the session for instant switching & preserving state
    private Pages.PosPage? _posPage;
    private Pages.DashboardPage? _dashboardPage;
    private Pages.StaffShiftPage? _shiftPage;
    private Pages.OrdersPage? _ordersPage;
    private Pages.ProductsPage? _productsPage;
    private Pages.ImportGoodsPage? _importPage;
    private Pages.StockAuditPage? _auditPage;
    private Pages.AiCopilotPage? _aiPage;
    private Pages.SettingsPage? _settingsPage;

    public EmployeeMainWindow()
    {
        InitializeComponent();
        AppSettingsService.ApplyTheme(AppSettingsService.Current.Theme);

        TxtCurrentStaffName.Text = AuthService.CurrentUser.FullName;
        TxtLiveClock.Text = DateTime.Now.ToString("HH:mm:ss");

        _clockTimer.Tick += (s, e) => TxtLiveClock.Text = DateTime.Now.ToString("HH:mm:ss");
        _clockTimer.Start();

        _statusTimer.Tick += async (s, e) => await RefreshHeaderStatusAsync();
        _statusTimer.Start();

        PosSessionState.StateChanged += RefreshShiftBadgeFromState;

        Closed += (s, e) =>
        {
            _clockTimer.Stop();
            _statusTimer.Stop();
            PosSessionState.StateChanged -= RefreshShiftBadgeFromState;
        };

        Loaded += async (s, e) =>
        {
            NavigateToPos();
            await RefreshHeaderStatusAsync();
        };
    }

    public void NavigateToPos()
    {
        _posPage ??= new Pages.PosPage();
        MainFrame.Navigate(_posPage);
        NavPos.IsChecked = true;
    }

    public void NavigateToImport()
    {
        _importPage ??= new Pages.ImportGoodsPage();
        MainFrame.Navigate(_importPage);
        NavImport.IsChecked = true;
    }

    public void NavigateToAudit()
    {
        _auditPage ??= new Pages.StockAuditPage();
        MainFrame.Navigate(_auditPage);
        NavAudit.IsChecked = true;
    }

    public void NavigateToShift()
    {
        _shiftPage ??= new Pages.StaffShiftPage();
        MainFrame.Navigate(_shiftPage);
        NavShift.IsChecked = true;
    }

    private void RefreshShiftBadgeFromState()
    {
        Dispatcher.Invoke(() =>
        {
            var shift = PosSessionState.CurrentShift;
            if (shift != null && string.Equals(shift.Status, "Open", StringComparison.OrdinalIgnoreCase))
            {
                TxtShiftStatus.Text = $"Ca #{shift.SessionId}: Đang mở";
                DotShiftStatus.Fill = new SolidColorBrush(Color.FromRgb(5, 150, 105));
            }
            else
            {
                TxtShiftStatus.Text = "Ca: Chưa mở";
                DotShiftStatus.Fill = new SolidColorBrush(Color.FromRgb(220, 38, 38));
            }

            int unread = PosSessionState.Notifications.Count(n => !n.IsRead);
            TxtNotificationCount.Text = unread.ToString();
        });
    }

    public async Task RefreshHeaderStatusAsync()
    {
        try
        {
            await _apiService.SendHeartbeatAsync(AuthService.CurrentUser.UserId, Environment.MachineName);

            var shiftRes = await _apiService.GetCurrentShiftAsync(AuthService.CurrentUser.UserId);
            if (shiftRes.Success)
            {
                PosSessionState.CurrentShift = shiftRes.Shift;
            }

            var products = await _apiService.GetProductsAsync();
            int lowStockCount = products.Count(p => p.Stock < 10);
            TxtLowStockBadge.Text = $"Tồn thấp: {lowStockCount}";

            var importRes = await _apiService.GetImportReceiptsAsync();
            int importCount = importRes.Success ? importRes.Items.Count : 0;
            TxtImportCountBadge.Text = $"Đơn nhập: {importCount}";

            // Populate real operational notifications if empty
            SyncOperationalNotifications(lowStockCount, importCount, products);
            RefreshShiftBadgeFromState();
        }
        catch { }
    }

    private static void SyncOperationalNotifications(int lowStockCount, int importCount, List<ProductItem> products)
    {
        void AddIfMissing(string id, string title, string message, string severity)
        {
            if (PosSessionState.Notifications.All(n => n.Id != id))
            {
                PosSessionState.Notifications.Insert(0, new StaffNotificationItem
                {
                    Id = id,
                    Title = title,
                    Message = message,
                    Severity = severity,
                    TimeText = DateTime.Now.ToString("HH:mm"),
                    IsRead = false
                });
            }
        }

        if (lowStockCount > 0)
        {
            AddIfMissing(
                $"low-stock-{lowStockCount}",
                "Cảnh báo tồn kho thấp",
                $"Hiện có {lowStockCount} sản phẩm có số lượng tồn dưới 10. Vui lòng kiểm tra Kho & HSD.",
                "Warning");
        }

        int nearExpiryCount = products.Count(p => p.IsNearExpiry || p.IsExpired);
        if (nearExpiryCount > 0)
        {
            AddIfMissing(
                $"near-expiry-{nearExpiryCount}",
                "Cảnh báo cận/hết hạn sử dụng",
                $"Phát hiện {nearExpiryCount} sản phẩm cần kiểm tra hạn sử dụng trên kệ.",
                "Danger");
        }

        if (importCount > 0)
        {
            AddIfMissing(
                $"import-{importCount}",
                "Phiếu nhập hàng",
                $"Có {importCount} phiếu nhập hàng trong danh sách hệ thống.",
                "Info");
        }
    }

    private void NavPos_Click(object sender, RoutedEventArgs e) => NavigateToPos();

    private void NavDashboard_Click(object sender, RoutedEventArgs e)
    {
        _dashboardPage ??= new Pages.DashboardPage();
        MainFrame.Navigate(_dashboardPage);
    }

    private void NavShift_Click(object sender, RoutedEventArgs e) => NavigateToShift();

    private void NavOrders_Click(object sender, RoutedEventArgs e)
    {
        _ordersPage ??= new Pages.OrdersPage();
        MainFrame.Navigate(_ordersPage);
    }

    private void NavProducts_Click(object sender, RoutedEventArgs e)
    {
        _productsPage ??= new Pages.ProductsPage();
        MainFrame.Navigate(_productsPage);
    }

    private void NavImport_Click(object sender, RoutedEventArgs e) => NavigateToImport();

    private void NavAudit_Click(object sender, RoutedEventArgs e) => NavigateToAudit();

    private void NavAi_Click(object sender, RoutedEventArgs e)
    {
        _aiPage ??= new Pages.AiCopilotPage();
        MainFrame.Navigate(_aiPage);
    }

    private void NavSettings_Click(object sender, RoutedEventArgs e)
    {
        _settingsPage ??= new Pages.SettingsPage();
        MainFrame.Navigate(_settingsPage);
    }

    private void BtnShiftStatusChip_Click(object sender, RoutedEventArgs e)
    {
        NavigateToShift();
    }

    private void BtnNotifications_Click(object sender, RoutedEventArgs e)
    {
        var popup = new NotificationsPopupWindow
        {
            Owner = this
        };
        popup.ShowDialog();
        RefreshShiftBadgeFromState();
    }

    private void BtnCloseShift_Click(object sender, RoutedEventArgs e)
    {
        NavigateToShift();
        _shiftPage?.OpenCloseShiftDialog();
    }

    private void BtnLogout_Click(object sender, RoutedEventArgs e)
    {
        string msg = PosSessionState.CurrentShift != null && string.Equals(PosSessionState.CurrentShift.Status, "Open", StringComparison.OrdinalIgnoreCase)
            ? $"Ca làm việc #{PosSessionState.CurrentShift.SessionId} vẫn đang mở.\nBạn có muốn đăng xuất khỏi tài khoản {AuthService.CurrentUser.FullName} không?"
            : $"Xác nhận đăng xuất khỏi tài khoản {AuthService.CurrentUser.FullName}?";

        var confirm = System.Windows.MessageBox.Show(
            msg,
            "Đăng xuất hệ thống",
            System.Windows.MessageBoxButton.YesNo,
            System.Windows.MessageBoxImage.Question);

        if (confirm == System.Windows.MessageBoxResult.Yes)
        {
            PosSessionState.ResetAllOnLogout();
            AuthService.ClearSession();
            var login = new LoginWindow();
            Application.Current.MainWindow = login;
            login.Show();
            Close();
        }
    }

    private void TitleBar_MouseDown(object sender, System.Windows.Input.MouseButtonEventArgs e)
    {
        if (e.ChangedButton == System.Windows.Input.MouseButton.Left)
        {
            DragMove();
        }
    }

    private void BtnCollapseSidebar_Click(object sender, RoutedEventArgs e) => SetSidebarCollapsed(true);
    private void BtnExpandSidebar_Click(object sender, RoutedEventArgs e) => SetSidebarCollapsed(false);

    private void SetSidebarCollapsed(bool collapsed)
    {
        _isSidebarCollapsed = collapsed;
        if (_isSidebarCollapsed)
        {
            ColSidebar.Width = new GridLength(68);
            if (PnlSidebarExpandedHeader != null) PnlSidebarExpandedHeader.Visibility = Visibility.Collapsed;
            if (PnlSidebarCollapsedHeader != null)
            {
                PnlSidebarCollapsedHeader.Visibility = Visibility.Visible;
                if (ImgMiniLogo != null) ImgMiniLogo.Visibility = Visibility.Visible;
                if (BorderExpandIcon != null) BorderExpandIcon.Visibility = Visibility.Collapsed;
            }
            if (TxtCloseShiftLabel != null) TxtCloseShiftLabel.Visibility = Visibility.Collapsed;
            if (TxtLogoutLabel != null) TxtLogoutLabel.Visibility = Visibility.Collapsed;
        }
        else
        {
            ColSidebar.Width = new GridLength(240);
            if (PnlSidebarExpandedHeader != null) PnlSidebarExpandedHeader.Visibility = Visibility.Visible;
            if (PnlSidebarCollapsedHeader != null) PnlSidebarCollapsedHeader.Visibility = Visibility.Collapsed;
            if (TxtCloseShiftLabel != null) TxtCloseShiftLabel.Visibility = Visibility.Visible;
            if (TxtLogoutLabel != null) TxtLogoutLabel.Visibility = Visibility.Visible;
        }
    }

    private void PnlSidebarCollapsedHeader_MouseEnter(object sender, System.Windows.Input.MouseEventArgs e)
    {
        if (ImgMiniLogo != null) ImgMiniLogo.Visibility = Visibility.Collapsed;
        if (BorderExpandIcon != null) BorderExpandIcon.Visibility = Visibility.Visible;
    }

    private void PnlSidebarCollapsedHeader_MouseLeave(object sender, System.Windows.Input.MouseEventArgs e)
    {
        if (ImgMiniLogo != null) ImgMiniLogo.Visibility = Visibility.Visible;
        if (BorderExpandIcon != null) BorderExpandIcon.Visibility = Visibility.Collapsed;
    }

    private void BtnMinimize_Click(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;
    private void BtnMaximize_Click(object sender, RoutedEventArgs e) => WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
    private void BtnWindowClose_Click(object sender, RoutedEventArgs e) => Close();
}
