using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using Desktop.Views;
using FontAwesome.Sharp;

namespace Desktop;

public class MainForm : Form
{
    private readonly DesktopNavigation _navigation = new("Quản trị");
    private Panel pnlHeader = null!;
    private Panel pnlSidebar = null!;
    private Panel pnlContent = null!;
    private Label lblAppTitle = null!;
    private Label lblAdminProfile = null!;
    private IconButton btnNotification = null!;
    private Button btnLogout = null!;
    private Panel pnlStatusBadge = null!;
    private IconButton btnToggleSidebar = null!;
    private IconButton btnSidebarLogout = null!;
    private readonly ToolTip _toolTip = new() { InitialDelay = 200, ReshowDelay = 100 };
    private bool _isSidebarCollapsed = false;
    private bool _userManuallyToggled = false;
    private readonly Dictionary<IconButton, string> _navTitles = new();

    // Nav Buttons
    private IconButton btnNavDashboard = null!;
    private IconButton btnNavProducts = null!;
    private IconButton btnNavCategories = null!;
    private IconButton btnNavSuppliers = null!;
    private IconButton btnNavImport = null!;
    private IconButton btnNavInventory = null!;
    private IconButton btnNavStockAudit = null!;
    private IconButton btnNavPosScan = null!;
    private IconButton btnNavOrders = null!;
    private IconButton btnNavCustomers = null!;
    private IconButton btnNavPromotions = null!;
    private IconButton btnNavAiCopilot = null!;
    private IconButton btnNavReports = null!;
    private IconButton btnNavEmployees = null!;
    private IconButton btnNavSettings = null!;

    private IconButton? _activeNavButton;

    // View Instances
    private DashboardView? _dashboardViewInstance;
    private DashboardView _dashboardView => _dashboardViewInstance ??= new();
    private ProductsView? _productsViewInstance;
    private ProductsView _productsView => _productsViewInstance ??= new();
    private CategoriesView? _categoriesViewInstance;
    private CategoriesView _categoriesView => _categoriesViewInstance ??= new();
    private SuppliersView? _suppliersViewInstance;
    private SuppliersView _suppliersView => _suppliersViewInstance ??= new();
    private ImportGoodsView? _importGoodsViewInstance;
    private ImportGoodsView _importGoodsView => _importGoodsViewInstance ??= new();
    private InventoryView? _inventoryViewInstance;
    private InventoryView _inventoryView => _inventoryViewInstance ??= new();
    private StockAuditView? _stockAuditViewInstance;
    private StockAuditView _stockAuditView => _stockAuditViewInstance ??= new();
    private PosScanView? _posScanViewInstance;
    private PosScanView _posScanView => _posScanViewInstance ??= new();
    private OrdersView? _ordersViewInstance;
    private OrdersView _ordersView => _ordersViewInstance ??= new();
    private CustomersView? _customersViewInstance;
    private CustomersView _customersView => _customersViewInstance ??= new();
    private PromotionsView? _promotionsViewInstance;
    private PromotionsView _promotionsView => _promotionsViewInstance ??= new();
    private AiCopilotView? _aiCopilotViewInstance;
    private AiCopilotView _aiCopilotView => _aiCopilotViewInstance ??= new();
    private ReportsView? _reportsViewInstance;
    private ReportsView _reportsView => _reportsViewInstance ??= new();
    private EmployeesView? _employeesViewInstance;
    private EmployeesView _employeesView => _employeesViewInstance ??= new();
    private SettingsView? _settingsViewInstance;
    private SettingsView _settingsView => _settingsViewInstance ??= new();

    public MainForm()
    {
        InitializeComponent();
        SelectNavButton(btnNavDashboard, _dashboardView);
    }

    private void InitializeComponent()
    {
        this.Text = "KATQ Smart - ENTERPRISE ERP & POS CONTROL CENTER";
        this.Size = new Size(1440, 900);
        this.MinimumSize = new Size(820, 540);
        this.StartPosition = FormStartPosition.CenterScreen;
        this.WindowState = FormWindowState.Maximized;
        this.BackColor = AppTheme.BackgroundGray;
        this.Font = AppTheme.FontBody;

        // --- 1. Top Header Panel (Height 62px, Fluent 2 Clean Design) ---
        pnlHeader = new Panel
        {
            Dock = DockStyle.Top,
            Height = 62,
            BackColor = AppTheme.SurfaceWhite,
            Padding = new Padding(10, 0, 15, 0)
        };
        pnlHeader.Paint += (s, e) =>
        {
            using var pen = new Pen(AppTheme.BorderLight, 1);
            e.Graphics.DrawLine(pen, 0, pnlHeader.Height - 1, pnlHeader.Width, pnlHeader.Height - 1);
        };

        // Sidebar Toggle Hamburger Button
        btnToggleSidebar = new IconButton
        {
            IconChar = IconChar.Bars,
            IconColor = AppTheme.TextPrimary,
            IconSize = 20,
            Size = new Size(38, 38),
            Location = new Point(10, 12),
            FlatStyle = FlatStyle.Flat,
            BackColor = Color.Transparent,
            Cursor = Cursors.Hand
        };
        btnToggleSidebar.FlatAppearance.BorderSize = 0;
        btnToggleSidebar.MouseEnter += (s, e) => btnToggleSidebar.BackColor = AppTheme.PrimarySubtle;
        btnToggleSidebar.MouseLeave += (s, e) => btnToggleSidebar.BackColor = Color.Transparent;
        btnToggleSidebar.Click += (s, e) =>
        {
            _userManuallyToggled = true;
            SetSidebarCollapsed(!_isSidebarCollapsed);
        };
        _toolTip.SetToolTip(btnToggleSidebar, "Thu gọn / Mở rộng menu (☰)");

        // KATQ Smart Logo (Top-Left Corner)
        var picLogo = new PictureBox
        {
            Size = new Size(130, 42),
            Location = new Point(54, 10),
            SizeMode = PictureBoxSizeMode.Zoom,
            BackColor = Color.Transparent
        };
        string logoPath = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Assets", "logo_katq.png");
        if (!System.IO.File.Exists(logoPath))
        {
            logoPath = @"D:\Laptrinhtrucquan\Desktop\Assets\logo_katq.png";
        }
        if (System.IO.File.Exists(logoPath))
        {
            try 
            { 
                using var originalBmp = new Bitmap(logoPath);
                var transparentBmp = new Bitmap(originalBmp);
                transparentBmp.MakeTransparent(Color.White);
                picLogo.Image = transparentBmp;
            } 
            catch { }
        }

        lblAppTitle = new Label
        {
            Text = "KATQ Smart  |  ENTERPRISE ERP CONTROL CENTER",
            Font = AppTheme.FontH2,
            ForeColor = AppTheme.TextPrimary,
            AutoSize = true,
            AutoEllipsis = true,
            Location = new Point(190, 18)
        };

        // Right Controls Flow (Notification, Profile Chip, Clock, Logout)
        var pnlHeaderRight = new FlowLayoutPanel
        {
            Dock = DockStyle.Right,
            AutoSize = true,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            BackColor = Color.Transparent,
            Padding = new Padding(0, 14, 0, 0)
        };

        pnlHeader.Resize += (s, e) =>
        {
            lblAppTitle.MaximumSize = new Size(Math.Max(50, pnlHeader.Width - pnlHeaderRight.Width - 210), 30);
        };

        // Server Ready Pill Badge
        pnlStatusBadge = new Panel
        {
            Height = 32,
            AutoSize = true,
            MinimumSize = new Size(150, 32),
            Margin = new Padding(0, 1, 8, 0),
            Padding = new Padding(12, 6, 12, 6),
            BackColor = AppTheme.SuccessSubtle
        };
        pnlStatusBadge.Paint += (s, e) =>
        {
            using var p = new Pen(Color.FromArgb(100, AppTheme.Success), 1f);
            e.Graphics.DrawRectangle(p, 0, 0, pnlStatusBadge.Width - 1, pnlStatusBadge.Height - 1);
        };
        var lblStatus = new Label
        {
            Text = "🟢 Server Online • POS Ready",
            Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
            ForeColor = AppTheme.Success,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleCenter,
            BackColor = Color.Transparent,
            AutoSize = true
        };
        pnlStatusBadge.Controls.Add(lblStatus);

        // Notifications Button (Bell)
        btnNotification = new IconButton
        {
            IconChar = IconChar.Bell,
            IconColor = AppTheme.Primary,
            IconSize = 18,
            Text = " (0)",
            TextImageRelation = TextImageRelation.ImageBeforeText,
            Font = AppTheme.FontBodyBold,
            ForeColor = AppTheme.Primary,
            BackColor = AppTheme.PrimarySubtle,
            FlatStyle = FlatStyle.Flat,
            Size = new Size(82, 32),
            Margin = new Padding(0, 1, 8, 0),
            Cursor = Cursors.Hand
        };
        btnNotification.FlatAppearance.BorderSize = 0;
        btnNotification.Click += (s, e) => ShowNotificationPopup();

        // Admin User Profile Chip
        lblAdminProfile = new Label
        {
            Text = "👤 Quản Trị Viên (Admin)",
            Font = AppTheme.FontBodyBold,
            ForeColor = AppTheme.TextPrimary,
            AutoSize = true,
            Margin = new Padding(8, 7, 8, 0),
            Cursor = Cursors.Hand
        };
        lblAdminProfile.Text = $"👤 {CurrentSession.FullName} ({CurrentSession.Role})";
        lblAdminProfile.Click += (s, e) => OpenAccountSettings();
        _toolTip.SetToolTip(lblAdminProfile, "Mở hồ sơ và đổi mật khẩu");

        // Realtime Clock Label
        var lblHeaderClock = new Label
        {
            Text = $"🕒 {DateTime.Now:HH:mm:ss}",
            Font = new Font("Segoe UI", 10.5f, FontStyle.Bold),
            ForeColor = AppTheme.Primary,
            Margin = new Padding(8, 6, 8, 0),
            AutoSize = true
        };
        var headerTimer = new System.Windows.Forms.Timer { Interval = 1000 };
        headerTimer.Tick += (s, e) => lblHeaderClock.Text = $"🕒 {DateTime.Now:HH:mm:ss}";
        headerTimer.Start();

        // Logout Button
        btnLogout = new Button
        {
            Text = "🚪 Đăng Xuất",
            Font = AppTheme.FontBodyBold,
            Size = new Size(130, 34),
            Margin = new Padding(10, 0, 0, 0),
            Cursor = Cursors.Hand
        };
        AppTheme.ApplyDangerButton(btnLogout, radius: 6);
        void Logout()
        {
            var result = MessageBox.Show("Bạn có chắc chắn muốn đăng xuất khỏi hệ thống quản trị?", "Xác nhận đăng xuất", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (result == DialogResult.Yes)
            {
                this.Hide();
                var loginForm = new LoginForm();
                loginForm.Show();
            }
        }
        btnLogout.Click += (_, _) => Logout();

        pnlHeaderRight.Controls.Add(pnlStatusBadge);
        pnlHeaderRight.Controls.Add(btnNotification);
        pnlHeaderRight.Controls.Add(lblAdminProfile);
        pnlHeaderRight.Controls.Add(lblHeaderClock);
        pnlHeaderRight.Controls.Add(btnLogout);

        pnlHeader.Controls.Add(btnToggleSidebar);
        pnlHeader.Controls.Add(picLogo);
        pnlHeader.Controls.Add(lblAppTitle);
        pnlHeader.Controls.Add(pnlHeaderRight);

        // --- 2. Left Sidebar Panel (Width 240px, Dark Navy #0B2545 Theme) ---
        pnlSidebar = new Panel
        {
            Dock = DockStyle.Left,
            Width = 240,
            BackColor = ThemeManager.SidebarBg,
            Padding = new Padding(0, 5, 0, 5),
            AutoScroll = true
        };

        btnNavDashboard = CreateNavButton("Dashboard Tổng Quan", IconChar.ChartLine);
        btnNavProducts = CreateNavButton("Sản Phẩm (Products)", IconChar.BoxOpen);
        btnNavCategories = CreateNavButton("Danh Mục (Category)", IconChar.FolderTree);
        btnNavSuppliers = CreateNavButton("Nhà Cung Cấp", IconChar.TruckLoading);
        btnNavImport = CreateNavButton("Nhập Hàng Kho", IconChar.FileImport);
        btnNavInventory = CreateNavButton("Quản Lý Tồn Kho", IconChar.BoxesStacked);
        btnNavStockAudit = CreateNavButton("Kiểm Kê & Cân Bằng", IconChar.ClipboardCheck);
        btnNavPosScan = CreateNavButton("Bán Hàng POS", IconChar.CashRegister);
        btnNavOrders = CreateNavButton("Quản Lý Đơn Hàng", IconChar.Receipt);
        btnNavCustomers = CreateNavButton("Khách Hàng Loyalty", IconChar.UserGroup);
        btnNavPromotions = CreateNavButton("Chương Trình Khuyến Mãi", IconChar.Tags);
        btnNavAiCopilot = CreateNavButton("Trợ Lý AI Bán Lẻ", IconChar.Robot);
        btnNavReports = CreateNavButton("Báo Cáo Enterprise", IconChar.ChartPie);
        btnNavEmployees = CreateNavButton("Nhân Viên & Ca Trực", IconChar.UsersCog);
        btnNavSettings = CreateNavButton("Cấu Hình System", IconChar.Sliders);

        btnNavDashboard.Click += (s, e) => SelectNavButton(btnNavDashboard, _dashboardView);
        btnNavProducts.Click += (s, e) => SelectNavButton(btnNavProducts, _productsView);
        btnNavCategories.Click += (s, e) => SelectNavButton(btnNavCategories, _categoriesView);
        btnNavSuppliers.Click += (s, e) => SelectNavButton(btnNavSuppliers, _suppliersView);
        btnNavImport.Click += (s, e) => SelectNavButton(btnNavImport, _importGoodsView);
        btnNavInventory.Click += (s, e) => SelectNavButton(btnNavInventory, _inventoryView);
        btnNavStockAudit.Click += (s, e) => SelectNavButton(btnNavStockAudit, _stockAuditView);
        btnNavPosScan.Click += (s, e) => SelectNavButton(btnNavPosScan, _posScanView);
        btnNavOrders.Click += (s, e) =>
        {
            SelectNavButton(btnNavOrders, _ordersView);
            _ = _ordersView.RefreshOrdersAsync();
        };
        btnNavCustomers.Click += (s, e) => SelectNavButton(btnNavCustomers, _customersView);
        btnNavPromotions.Click += (s, e) => SelectNavButton(btnNavPromotions, _promotionsView);
        btnNavAiCopilot.Click += (s, e) => SelectNavButton(btnNavAiCopilot, _aiCopilotView);
        btnNavReports.Click += (s, e) => SelectNavButton(btnNavReports, _reportsView);
        btnNavEmployees.Click += (s, e) => SelectNavButton(btnNavEmployees, _employeesView);
        btnNavSettings.Click += (s, e) => SelectNavButton(btnNavSettings, _settingsView);

        pnlSidebar.Controls.Add(btnNavSettings);
        pnlSidebar.Controls.Add(btnNavEmployees);
        pnlSidebar.Controls.Add(btnNavReports);
        pnlSidebar.Controls.Add(btnNavAiCopilot);
        pnlSidebar.Controls.Add(btnNavPromotions);
        pnlSidebar.Controls.Add(btnNavCustomers);
        pnlSidebar.Controls.Add(btnNavOrders);
        pnlSidebar.Controls.Add(btnNavPosScan);
        pnlSidebar.Controls.Add(btnNavStockAudit);
        pnlSidebar.Controls.Add(btnNavInventory);
        pnlSidebar.Controls.Add(btnNavImport);
        pnlSidebar.Controls.Add(btnNavSuppliers);
        pnlSidebar.Controls.Add(btnNavCategories);
        pnlSidebar.Controls.Add(btnNavProducts);
        pnlSidebar.Controls.Add(btnNavDashboard);

        // Sidebar Bottom Logout Button
        btnSidebarLogout = new IconButton
        {
            Dock = DockStyle.Bottom,
            Height = 44,
            Text = "  Đăng Xuất",
            IconChar = IconChar.SignOutAlt,
            IconColor = AppTheme.Danger,
            IconSize = 18,
            Font = AppTheme.FontBodyBold,
            ForeColor = AppTheme.Danger,
            BackColor = AppTheme.SidebarBg,
            FlatStyle = FlatStyle.Flat,
            TextImageRelation = TextImageRelation.ImageBeforeText,
            ImageAlign = ContentAlignment.MiddleLeft,
            TextAlign = ContentAlignment.MiddleLeft,
            Padding = new Padding(16, 0, 0, 0),
            Cursor = Cursors.Hand
        };
        btnSidebarLogout.FlatAppearance.BorderSize = 0;
        btnSidebarLogout.MouseEnter += (s, e) => { btnSidebarLogout.BackColor = Color.FromArgb(45, 20, 25); };
        btnSidebarLogout.MouseLeave += (s, e) => { btnSidebarLogout.BackColor = AppTheme.SidebarBg; };
        btnSidebarLogout.Click += (s, e) => btnLogout.PerformClick();
        pnlSidebar.Controls.Add(btnSidebarLogout);

        // --- 3. Content Panel ---
        pnlContent = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = AppTheme.BackgroundGray
        };

        void OpenPage(IconButton button, UserControl view)
        {
            SelectNavButton(button, view);
            if (view is OrdersView orders) _ = orders.RefreshOrdersAsync();
        }
        _navigation.AddPage("Tổng quan", btnNavDashboard, () => OpenPage(btnNavDashboard, _dashboardView));
        _navigation.AddGroup("Hàng hóa",
            ("Sản phẩm", btnNavProducts, () => OpenPage(btnNavProducts, _productsView)),
            ("Danh mục", btnNavCategories, () => OpenPage(btnNavCategories, _categoriesView)),
            ("Nhà cung cấp", btnNavSuppliers, () => OpenPage(btnNavSuppliers, _suppliersView)));
        _navigation.AddGroup("Kho hàng",
            ("Nhập hàng", btnNavImport, () => OpenPage(btnNavImport, _importGoodsView)),
            ("Tồn kho", btnNavInventory, () => OpenPage(btnNavInventory, _inventoryView)),
            ("Kiểm kê", btnNavStockAudit, () => OpenPage(btnNavStockAudit, _stockAuditView)));
        _navigation.AddGroup("Bán hàng",
            ("Bán hàng POS", btnNavPosScan, () => OpenPage(btnNavPosScan, _posScanView)),
            ("Đơn hàng", btnNavOrders, () => OpenPage(btnNavOrders, _ordersView)),
            ("Khách hàng", btnNavCustomers, () => OpenPage(btnNavCustomers, _customersView)),
            ("Khuyến mãi", btnNavPromotions, () => OpenPage(btnNavPromotions, _promotionsView)));
        _navigation.AddPage("Báo cáo", btnNavReports, () => OpenPage(btnNavReports, _reportsView));
        _navigation.AddGroup("Quản lý",
            ("Nhân viên", btnNavEmployees, () => OpenPage(btnNavEmployees, _employeesView)),
            ("Trợ lý AI", btnNavAiCopilot, () => OpenPage(btnNavAiCopilot, _aiCopilotView)),
            ("Cài đặt", btnNavSettings, () => OpenPage(btnNavSettings, _settingsView)));
        _navigation.AddCommand("Hồ sơ", OpenAccountSettings);
        _navigation.AddCommand("Thông báo", ShowNotificationPopup);
        _navigation.SetLogoutAction(Logout);
        _navigation.Attach(this, pnlContent);
        FormClosed += (_, _) => { headerTimer.Stop(); headerTimer.Dispose(); };
    }

    private void SetSidebarCollapsed(bool collapsed)
    {
        _isSidebarCollapsed = collapsed;
        pnlSidebar.SuspendLayout();
        if (_isSidebarCollapsed)
        {
            pnlSidebar.Width = 68;
            foreach (var kvp in _navTitles)
            {
                var btn = kvp.Key;
                btn.Text = "";
                btn.ImageAlign = ContentAlignment.MiddleCenter;
                btn.TextAlign = ContentAlignment.MiddleCenter;
                btn.Padding = new Padding(0);
                _toolTip.SetToolTip(btn, kvp.Value);
            }
            if (btnSidebarLogout != null)
            {
                btnSidebarLogout.Text = "";
                btnSidebarLogout.ImageAlign = ContentAlignment.MiddleCenter;
                btnSidebarLogout.TextAlign = ContentAlignment.MiddleCenter;
                btnSidebarLogout.Padding = new Padding(0);
                _toolTip.SetToolTip(btnSidebarLogout, "Đăng Xuất");
            }
        }
        else
        {
            pnlSidebar.Width = 240;
            foreach (var kvp in _navTitles)
            {
                var btn = kvp.Key;
                btn.Text = "  " + kvp.Value;
                btn.ImageAlign = ContentAlignment.MiddleLeft;
                btn.TextAlign = ContentAlignment.MiddleLeft;
                btn.Padding = new Padding(16, 0, 0, 0);
                _toolTip.SetToolTip(btn, null);
            }
            if (btnSidebarLogout != null)
            {
                btnSidebarLogout.Text = "  Đăng Xuất";
                btnSidebarLogout.ImageAlign = ContentAlignment.MiddleLeft;
                btnSidebarLogout.TextAlign = ContentAlignment.MiddleLeft;
                btnSidebarLogout.Padding = new Padding(16, 0, 0, 0);
                _toolTip.SetToolTip(btnSidebarLogout, null);
            }
        }
        pnlSidebar.ResumeLayout(true);
    }

    private void OnMainFormResize()
    {
        if (this.WindowState == FormWindowState.Minimized) return;

        int w = this.ClientSize.Width;

        // Auto collapse sidebar if narrow (<1050), auto expand if >=1050 unless user toggled
        if (!_userManuallyToggled)
        {
            if (w < 1050 && !_isSidebarCollapsed)
                SetSidebarCollapsed(true);
            else if (w >= 1050 && _isSidebarCollapsed)
                SetSidebarCollapsed(false);
        }

        // Header responsiveness
        if (pnlStatusBadge != null)
            pnlStatusBadge.Visible = (w >= 1050);

        if (lblAdminProfile != null)
        {
            if (w < 820)
                lblAdminProfile.Visible = false;
            else
            {
                lblAdminProfile.Visible = true;
                lblAdminProfile.Text = w < 960 ? "👤 Admin" : "👤 Quản trị viên (Admin)";
            }
        }

        if (lblAppTitle != null)
        {
            if (w < 780)
                lblAppTitle.Text = "KATQ Smart";
            else
                lblAppTitle.Text = "KATQ Smart  |  ENTERPRISE ERP POS CONTROL CENTER";
        }
    }

    private IconButton CreateNavButton(string text, IconChar icon)
    {
        var btn = new IconButton
        {
            Dock = DockStyle.Top,
            Height = 44,
            Text = "  " + text,
            IconChar = icon,
            IconColor = AppTheme.SidebarText,
            IconSize = 18,
            Font = AppTheme.FontBody,
            ForeColor = AppTheme.SidebarText,
            BackColor = AppTheme.SidebarBg,
            FlatStyle = FlatStyle.Flat,
            TextImageRelation = TextImageRelation.ImageBeforeText,
            ImageAlign = ContentAlignment.MiddleLeft,
            TextAlign = ContentAlignment.MiddleLeft,
            Padding = new Padding(16, 0, 0, 0),
            Cursor = Cursors.Hand
        };
        btn.FlatAppearance.BorderSize = 0;
        _navTitles[btn] = text;

        btn.Paint += (s, e) =>
        {
            if (btn == _activeNavButton)
            {
                // Draw 3px Accent bar on left edge (Fluent 2 Sidebar active indicator)
                using var accentBar = new SolidBrush(AppTheme.SidebarAccent);
                e.Graphics.FillRectangle(accentBar, 0, 6, 3, btn.Height - 12);
            }
        };

        btn.MouseEnter += (s, e) =>
        {
            if (btn != _activeNavButton)
            {
                btn.BackColor = AppTheme.SidebarHover;
                btn.ForeColor = Color.White;
                btn.IconColor = Color.White;
            }
        };

        btn.MouseLeave += (s, e) =>
        {
            if (btn != _activeNavButton)
            {
                btn.BackColor = AppTheme.SidebarBg;
                btn.ForeColor = AppTheme.SidebarText;
                btn.IconColor = AppTheme.SidebarText;
            }
        };

        return btn;
    }

    private void OpenAccountSettings()
    {
        using var form = new AccountSettingsForm();
        form.ShowDialog(this);
        lblAdminProfile.Text = $"👤 {CurrentSession.FullName} ({CurrentSession.Role})";
    }

    private void SelectNavButton(IconButton navBtn, UserControl view)
    {
        _navigation.SetActive(navBtn);
        if (_activeNavButton != null)
        {
            _activeNavButton.BackColor = AppTheme.SidebarBg;
            _activeNavButton.ForeColor = AppTheme.SidebarText;
            _activeNavButton.IconColor = AppTheme.SidebarText;
            _activeNavButton.Font = AppTheme.FontBody;
            _activeNavButton.Invalidate();
        }

        _activeNavButton = navBtn;
        _activeNavButton.BackColor = AppTheme.SidebarActive;
        _activeNavButton.ForeColor = Color.White;
        _activeNavButton.IconColor = Color.White;
        _activeNavButton.Font = AppTheme.FontBodyBold;
        _activeNavButton.Invalidate();

        pnlContent.Controls.Clear();
        view.Dock = DockStyle.Fill;
        pnlContent.Controls.Add(view);
    }

    public void NavigateToOrders()
    {
        if (btnNavOrders != null)
        {
            SelectNavButton(btnNavOrders, _ordersView);
            _ = _ordersView.RefreshOrdersAsync();
        }
    }

    private Form? _notificationPopup;

    private void ShowNotificationPopup()
    {
        if (_notificationPopup != null && !_notificationPopup.IsDisposed)
        {
            _notificationPopup.Close();
            _notificationPopup = null;
            return;
        }

        var popup = new Form
        {
            FormBorderStyle = FormBorderStyle.None,
            ShowInTaskbar = false,
            StartPosition = FormStartPosition.Manual,
            Size = new Size(360, 290),
            BackColor = AppTheme.SurfaceWhite,
            TopMost = true
        };

        // Position popup right below btnNotification
        Point btnScreenLocation = _navigation.Menu.PointToScreen(Point.Empty);
        int popupX = btnScreenLocation.X + _navigation.Menu.Width - popup.Width - 12;
        int popupY = btnScreenLocation.Y + _navigation.Menu.Height + 6;
        popup.Location = new Point(popupX, popupY);

        // Border & shadow drawing
        popup.Paint += (s, e) =>
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using var borderPen = new Pen(AppTheme.BorderLight, 1.5f);
            e.Graphics.DrawRectangle(borderPen, 0, 0, popup.Width - 1, popup.Height - 1);
        };

        // Header
        var pnlHeader = new Panel
        {
            Dock = DockStyle.Top,
            Height = 44,
            BackColor = AppTheme.BackgroundGray,
            Padding = new Padding(14, 10, 14, 8)
        };
        var lblTitle = new Label
        {
            Text = "🔔 Thông Báo Hệ Thống",
            Font = AppTheme.FontBodyBold,
            ForeColor = AppTheme.TextPrimary,
            AutoSize = true,
            Location = new Point(14, 12)
        };
        var btnClose = new Button
        {
            Text = "✕",
            Font = new Font("Segoe UI", 9f, FontStyle.Bold),
            ForeColor = AppTheme.TextSecondary,
            FlatStyle = FlatStyle.Flat,
            Size = new Size(26, 24),
            Location = new Point(popup.Width - 36, 10),
            Cursor = Cursors.Hand
        };
        btnClose.FlatAppearance.BorderSize = 0;
        btnClose.Click += (s, e) => popup.Close();

        pnlHeader.Controls.Add(lblTitle);
        pnlHeader.Controls.Add(btnClose);

        // Body Content
        var pnlBody = new Panel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(16),
            BackColor = AppTheme.SurfaceWhite
        };

        var picEmpty = new IconPictureBox
        {
            IconChar = IconChar.BellSlash,
            IconColor = Color.FromArgb(160, 185, 205),
            IconSize = 48,
            Size = new Size(48, 48),
            Location = new Point((popup.Width - 48) / 2, 35),
            BackColor = Color.Transparent
        };

        var lblEmpty = new Label
        {
            Text = "Hiện tại không có thông báo mới nào",
            Font = AppTheme.FontBodyBold,
            ForeColor = AppTheme.TextPrimary,
            TextAlign = ContentAlignment.MiddleCenter,
            AutoSize = false,
            Size = new Size(320, 24),
            Location = new Point(10, 95)
        };

        var lblSub = new Label
        {
            Text = "Các cảnh báo về tồn kho, hết hạn sử dụng hoặc đơn hàng mới sẽ xuất hiện tại đây theo thời gian thực.",
            Font = AppTheme.FontCaption,
            ForeColor = AppTheme.TextSecondary,
            TextAlign = ContentAlignment.MiddleCenter,
            AutoSize = false,
            Size = new Size(300, 40),
            Location = new Point(20, 120)
        };

        pnlBody.Controls.Add(picEmpty);
        pnlBody.Controls.Add(lblEmpty);
        pnlBody.Controls.Add(lblSub);

        // Bottom action
        var pnlBottom = new Panel
        {
            Dock = DockStyle.Bottom,
            Height = 42,
            BackColor = AppTheme.BackgroundGray,
            Padding = new Padding(10, 6, 10, 6)
        };
        var btnClearAll = new Button
        {
            Text = "Đánh dấu đã đọc tất cả",
            Font = AppTheme.FontCaption,
            ForeColor = AppTheme.Primary,
            FlatStyle = FlatStyle.Flat,
            Dock = DockStyle.Fill,
            Cursor = Cursors.Hand
        };
        btnClearAll.FlatAppearance.BorderSize = 0;
        btnClearAll.Click += (s, e) =>
        {
            popup.Close();
            AntdUI.Message.success(this, "Đã xóa toàn bộ thông báo hệ thống.");
        };
        pnlBottom.Controls.Add(btnClearAll);

        popup.Controls.Add(pnlBody);
        popup.Controls.Add(pnlBottom);
        popup.Controls.Add(pnlHeader);

        // Close on blur (when user clicks outside)
        popup.Deactivate += (s, e) => popup.Close();

        _notificationPopup = popup;
        popup.Show(this);
    }
}
