using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;
using SmartSupermarket.POS.Services;
using Wpf.Ui.Controls;

namespace SmartSupermarket.POS.Views.Windows;

public partial class AdminMainWindow : FluentWindow
{
    private readonly DispatcherTimer _clockTimer = new() { Interval = TimeSpan.FromSeconds(1) };
    private readonly Dictionary<string, Page> _pageCache = new();
    private bool _isSidebarCollapsed = false;

    public AdminMainWindow()
    {
        InitializeComponent();
        AppSettingsService.ApplyTheme(AppSettingsService.Current.Theme);

        TxtUserProfile.Text = $"{AuthService.CurrentUser.FullName} ({AuthService.CurrentUser.Role})";
        TxtLiveClock.Text = DateTime.Now.ToString("HH:mm:ss");
        _clockTimer.Tick += (s, e) => TxtLiveClock.Text = DateTime.Now.ToString("HH:mm:ss");
        _clockTimer.Start();
        Closed += (s, e) => _clockTimer.Stop();

        Loaded += (s, e) => NavigateTo("Dashboard");
    }

    public void NavigateTo(string route)
    {
        if (!_pageCache.TryGetValue(route, out var page))
        {
            page = route switch
            {
                "Dashboard" => new Pages.DashboardPage(),
                "Pos" => new Pages.PosPage(),
                "Orders" => new Pages.OrdersPage(),
                "Products" => new Pages.ProductsPage(),
                "Categories" => new Pages.CategoriesPage(),
                "Suppliers" => new Pages.SuppliersPage(),
                "Import" => new Pages.ImportGoodsPage(),
                "Inventory" => new Pages.InventoryPage(),
                "Audit" => new Pages.StockAuditPage(),
                "Customers" => new Pages.CustomersPage(),
                "Promotions" => new Pages.PromotionsPage(),
                "Reports" => new Pages.ReportsPage(),
                "Employees" => new Pages.EmployeesPage(),
                "Ai" => new Pages.AiCopilotPage(),
                "Settings" => new Pages.SettingsPage(),
                _ => new Pages.DashboardPage()
            };
            _pageCache[route] = page;
        }

        MainFrame.Navigate(page);

        var targetNav = route switch
        {
            "Dashboard" => NavDashboard,
            "Pos" => NavPos,
            "Orders" => NavOrders,
            "Products" => NavProducts,
            "Categories" => NavCategories,
            "Suppliers" => NavSuppliers,
            "Import" => NavImport,
            "Inventory" => NavInventory,
            "Audit" => NavAudit,
            "Customers" => NavCustomers,
            "Promotions" => NavPromotions,
            "Reports" => NavReports,
            "Employees" => NavEmployees,
            "Ai" => NavAi,
            "Settings" => NavSettings,
            _ => NavDashboard
        };
        targetNav.IsChecked = true;
    }

    private void Nav_Click(object sender, RoutedEventArgs e)
    {
        if (sender is RadioButton rb && rb.CommandParameter is string route)
        {
            NavigateTo(route);
        }
    }

    private void BtnLogout_Click(object sender, RoutedEventArgs e)
    {
        var confirm = System.Windows.MessageBox.Show(
            "Xác nhận đăng xuất khỏi tài khoản Quản trị?",
            "Đăng xuất",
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

    private void BtnCollapseSidebar_Click(object sender, RoutedEventArgs e) => SetSidebarCollapsed(true);
    private void BtnExpandSidebar_Click(object sender, MouseButtonEventArgs e) => SetSidebarCollapsed(false);

    private void SetSidebarCollapsed(bool collapsed)
    {
        _isSidebarCollapsed = collapsed;
        ColSidebar.Width = new GridLength(collapsed ? 68 : 244);
        PnlSidebarExpandedHeader.Visibility = collapsed ? Visibility.Collapsed : Visibility.Visible;
        PnlSidebarCollapsedHeader.Visibility = collapsed ? Visibility.Visible : Visibility.Collapsed;
        if (ImgMiniLogo != null) ImgMiniLogo.Visibility = Visibility.Visible;
        if (BorderExpandIcon != null) BorderExpandIcon.Visibility = Visibility.Collapsed;
        TxtLogoutLabel.Visibility = collapsed ? Visibility.Collapsed : Visibility.Visible;
        var vis = collapsed ? Visibility.Collapsed : Visibility.Visible;
        GrpSales.Visibility = vis;
        GrpInventory.Visibility = vis;
        GrpCustomer.Visibility = vis;
        GrpAdmin.Visibility = vis;
    }

    private void PnlSidebarCollapsedHeader_MouseEnter(object sender, MouseEventArgs e)
    {
        if (ImgMiniLogo != null) ImgMiniLogo.Visibility = Visibility.Collapsed;
        if (BorderExpandIcon != null) BorderExpandIcon.Visibility = Visibility.Visible;
    }

    private void PnlSidebarCollapsedHeader_MouseLeave(object sender, MouseEventArgs e)
    {
        if (ImgMiniLogo != null) ImgMiniLogo.Visibility = Visibility.Visible;
        if (BorderExpandIcon != null) BorderExpandIcon.Visibility = Visibility.Collapsed;
    }

    private void TitleBar_MouseDown(object sender, MouseButtonEventArgs e) { if (e.ChangedButton == MouseButton.Left) DragMove(); }
    private void BtnMinimize_Click(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;
    private void BtnMaximize_Click(object sender, RoutedEventArgs e) => WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
    private void BtnWindowClose_Click(object sender, RoutedEventArgs e) => Close();
}
