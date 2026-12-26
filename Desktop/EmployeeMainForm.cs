using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;
using FontAwesome.Sharp;
using Desktop.Views;

namespace Desktop;

public class EmployeeMainForm : Form
{
    private readonly DesktopNavigation _navigation = new("Nhân viên");
    private Panel pnlHeader = null!;
    private Panel pnlSidebar = null!;
    private Panel pnlContent = null!;
    
    private IconButton? _activeNavButton;

    // 8 Specialized Staff Modules
    private PosScanView? _posScanViewInstance;
    private PosScanView _posScanView
    {
        get
        {
            if (_posScanViewInstance == null)
            {
                _posScanViewInstance = new PosScanView();
                _posScanViewInstance.OrderCompleted += async () => await _notificationsView.LoadNotificationsAsync();
            }
            return _posScanViewInstance;
        }
    }
    private InventoryView? _inventoryViewInstance;
    private InventoryView _inventoryView => _inventoryViewInstance ??= new();
    private ImportGoodsView? _importGoodsViewInstance;
    private ImportGoodsView _importGoodsView => _importGoodsViewInstance ??= new();
    private StockAuditView? _stockAuditViewInstance;
    private StockAuditView _stockAuditView => _stockAuditViewInstance ??= new();
    private readonly StaffNotificationsView _notificationsView = new();
    private StaffShiftView? _staffShiftViewInstance;
    private StaffShiftView _staffShiftView => _staffShiftViewInstance ??= new();
    private StaffDashboardView? _staffDashboardViewInstance;
    private StaffDashboardView _staffDashboardView => _staffDashboardViewInstance ??= new();
    private AiCopilotView? _aiCopilotViewInstance;
    private AiCopilotView _aiCopilotView => _aiCopilotViewInstance ??= new();

    // Top Header Status Badges & Controls
    private Control _badgeNotify = null!;
    private Control _badgeShift = null!;
    private Control _badgeImport = null!;
    private Control _badgeStock = null!;
    private Label _lblUser = null!;
    private Label _lblSystemTitle = null!;
    private Form? _notificationPopup;
    private Label lblClock = null!;
    private System.Windows.Forms.Timer _clockTimer = null!;
    private IconButton btnToggleSidebar = null!;
    private IconButton btnBottomLogout = null!;
    private readonly ToolTip _toolTip = new() { InitialDelay = 200, ReshowDelay = 100 };
    private bool _isSidebarCollapsed = false;
    private bool _userManuallyToggled = false;
    private readonly Dictionary<IconButton, string> _navTitles = new();

    public EmployeeMainForm()
    {
        InitializeComponent();
        _notificationsView.AlertsChanged += UpdateStockBadges;
        Shown += async (_, _) => await _notificationsView.LoadNotificationsAsync();
        UpdateStockBadges();
        var defaultNavBtn = pnlSidebar.Controls["btnNavPos"] as IconButton;
        if (defaultNavBtn != null)
        {
            SelectNavButton(defaultNavBtn, _posScanView);
        }
        StartHeartbeat();
    }

    private void UpdateStockBadges()
    {
        if (_badgeNotify?.Controls.Count > 0)
            _badgeNotify.Controls[0].Text = $"🔔 Thông báo: {_notificationsView.UnreadCount}";
        if (_badgeStock?.Controls.Count > 0)
            _badgeStock.Controls[0].Text = $"📊 Tồn thấp: {_notificationsView.Alerts.Count}";
    }

    private void InitializeComponent()
    {
        this.Text = "KATQ Smart  |  STAFF ENTERPRISE POS & WORKSTATION";
        this.Size = new Size(1440, 900);
        this.MinimumSize = new Size(820, 540);
        this.WindowState = FormWindowState.Maximized;
        this.StartPosition = FormStartPosition.CenterScreen;
        this.BackColor = AppTheme.BackgroundGray;

        // ==============================================================
        // 1. TOPBAR HEADER (Fluent 2 Style, Status Badges & Realtime Clock)
        // ==============================================================
        pnlHeader = new Panel
        {
            Dock = DockStyle.Top,
            Height = 62,
            BackColor = AppTheme.SurfaceWhite,
            Padding = new Padding(10, 0, 15, 0)
        };
        pnlHeader.Paint += (s, e) =>
        {
            using var p = new Pen(AppTheme.BorderLight, 1);
            e.Graphics.DrawLine(p, 0, pnlHeader.Height - 1, pnlHeader.Width, pnlHeader.Height - 1);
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

        // Logo
        var picLogo = new PictureBox
        {
            Size = new Size(130, 42),
            Location = new Point(54, 10),
            SizeMode = PictureBoxSizeMode.Zoom,
            BackColor = Color.Transparent
        };
        string logoPath = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Assets", "logo_katq.png");
        if (!System.IO.File.Exists(logoPath)) logoPath = @"D:\Laptrinhtrucquan\Desktop\Assets\logo_katq.png";
        if (System.IO.File.Exists(logoPath))
        {
            try
            {
                using var bmp = new Bitmap(logoPath);
                var transBmp = new Bitmap(bmp);
                transBmp.MakeTransparent(Color.White);
                picLogo.Image = transBmp;
            }
            catch { }
        }

        _lblSystemTitle = new Label
        {
            Text = "KATQ Smart  |  STAFF WORKSTATION",
            Font = AppTheme.FontH2,
            ForeColor = AppTheme.TextPrimary,
            AutoSize = true,
            AutoEllipsis = true,
            Location = new Point(190, 18)
        };

        // Right side Status Badges container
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
            _lblSystemTitle.MaximumSize = new Size(Math.Max(50, pnlHeader.Width - pnlHeaderRight.Width - 210), 30);
        };

        // Badge 1: Ca làm
        _badgeShift = CreateTopStatusBadge("🟢 Ca làm: Đang mở", AppTheme.SuccessSubtle, AppTheme.Success);
        // Badge 2: Đơn nhập hôm nay
        _badgeImport = CreateTopStatusBadge("📦 Đơn nhập: 0", AppTheme.PrimarySubtle, AppTheme.Primary);
        // Badge 3: Thông báo (Clickable Popup)
        _badgeNotify = CreateTopStatusBadge("🔔 Thông báo: 0", AppTheme.PrimarySubtle, AppTheme.Primary);
        _badgeNotify.Cursor = Cursors.Hand;
        _badgeNotify.Click += (s, e) => ShowNotificationPopup();
        foreach (Control c in _badgeNotify.Controls)
        {
            c.Cursor = Cursors.Hand;
            c.Click += (s, e) => ShowNotificationPopup();
        }

        // Badge 4: Tồn kho thấp
        _badgeStock = CreateTopStatusBadge("📊 Tồn thấp: 0", AppTheme.SuccessSubtle, AppTheme.Success);
        // Badge 5: User
        _lblUser = new Label
        {
            Text = "👤 Thu Ngân (Staff)",
            Font = AppTheme.FontBodyBold,
            ForeColor = AppTheme.TextPrimary,
            Margin = new Padding(8, 7, 8, 0),
            AutoSize = true,
            Cursor = Cursors.Hand
        };
        _lblUser.Text = $"👤 {CurrentSession.FullName} ({CurrentSession.Role})";
        _lblUser.Click += (s, e) => OpenAccountSettings();
        _toolTip.SetToolTip(_lblUser, "Mở hồ sơ và đổi mật khẩu");
        // Badge 6: Clock
        lblClock = new Label
        {
            Text = $"🕒 {DateTime.Now:HH:mm:ss}",
            Font = new Font("Segoe UI", 10.5f, FontStyle.Bold),
            ForeColor = AppTheme.Primary,
            Margin = new Padding(8, 6, 8, 0),
            AutoSize = true
        };
        _clockTimer = new System.Windows.Forms.Timer { Interval = 1000 };
        _clockTimer.Tick += (s, e) => lblClock.Text = $"🕒 {DateTime.Now:HH:mm:ss}";
        _clockTimer.Start();

        // Logout Button
        var btnLogout = new Button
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
            var res = MessageBox.Show("Bạn có muốn đăng xuất khỏi phiên làm việc thu ngân?", "Xác nhận", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (res == DialogResult.Yes)
            {
                this.Hide();
                var login = new LoginForm();
                login.Show();
            }
        }
        btnLogout.Click += (_, _) => Logout();

        pnlHeaderRight.Controls.Add(_badgeShift);
        pnlHeaderRight.Controls.Add(_badgeImport);
        pnlHeaderRight.Controls.Add(_badgeNotify);
        pnlHeaderRight.Controls.Add(_badgeStock);
        pnlHeaderRight.Controls.Add(_lblUser);
        pnlHeaderRight.Controls.Add(lblClock);
        pnlHeaderRight.Controls.Add(btnLogout);

        pnlHeader.Controls.Add(btnToggleSidebar);
        pnlHeader.Controls.Add(picLogo);
        pnlHeader.Controls.Add(_lblSystemTitle);
        pnlHeader.Controls.Add(pnlHeaderRight);

        // ==============================================================
        // 2. SIDEBAR PANEL (8 Chuyên Mục Chuẩn Yêu Cầu, Dark Navy Fluent 2)
        // ==============================================================
        pnlSidebar = new Panel
        {
            Dock = DockStyle.Left,
            Width = 230,
            BackColor = AppTheme.SidebarBg,
            Padding = new Padding(0, 8, 0, 8),
            AutoScroll = true
        };

        var btnPos = CreateNavButton("btnNavPos", "POS Bán hàng", IconChar.CashRegister);
        var btnInventory = CreateNavButton("btnNavInventory", "Kho Hàng HSD", IconChar.Warehouse);
        var btnImport = CreateNavButton("btnNavImport", "Nhập hàng", IconChar.TruckLoading);
        var btnAudit = CreateNavButton("btnNavAudit", "Kiểm kê", IconChar.ClipboardCheck);
        var btnShift = CreateNavButton("btnNavShift", "Ca làm việc", IconChar.Clock);
        var btnDashboard = CreateNavButton("btnNavDashboard", "Dashboard", IconChar.ChartLine);
        var btnAi = CreateNavButton("btnNavAi", "Trợ Lý AI Bán Lẻ", IconChar.Robot);

        btnPos.Click += (s, e) => SelectNavButton(btnPos, _posScanView);
        btnInventory.Click += (s, e) => SelectNavButton(btnInventory, _inventoryView);
        btnImport.Click += (s, e) => SelectNavButton(btnImport, _importGoodsView);
        btnAudit.Click += (s, e) => SelectNavButton(btnAudit, _stockAuditView);
        btnShift.Click += (s, e) => SelectNavButton(btnShift, _staffShiftView);
        btnDashboard.Click += (s, e) => SelectNavButton(btnDashboard, _staffDashboardView);
        btnAi.Click += (s, e) => SelectNavButton(btnAi, _aiCopilotView);

        // Add in reverse because Dock = Top stacks them
        pnlSidebar.Controls.Add(btnAi);
        pnlSidebar.Controls.Add(btnDashboard);
        pnlSidebar.Controls.Add(btnShift);
        pnlSidebar.Controls.Add(btnAudit);
        pnlSidebar.Controls.Add(btnImport);
        pnlSidebar.Controls.Add(btnInventory);
        pnlSidebar.Controls.Add(btnPos);

        // Bottom Logout on Sidebar
        btnBottomLogout = new IconButton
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
        btnBottomLogout.FlatAppearance.BorderSize = 0;
        btnBottomLogout.Click += (s, e) => btnLogout.PerformClick();
        pnlSidebar.Controls.Add(btnBottomLogout);

        // ==============================================================
        // 3. CONTENT PANEL
        // ==============================================================
        pnlContent = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = AppTheme.BackgroundGray
        };

        var btnNotifications = CreateNavButton("btnNavNotifications", "Thông báo", IconChar.Bell);
        _navigation.AddPage("Bán hàng POS", btnPos, () => SelectNavButton(btnPos, _posScanView));
        _navigation.AddGroup("Kho hàng",
            ("Tồn kho", btnInventory, () => SelectNavButton(btnInventory, _inventoryView)),
            ("Nhập hàng", btnImport, () => SelectNavButton(btnImport, _importGoodsView)),
            ("Kiểm kê", btnAudit, () => SelectNavButton(btnAudit, _stockAuditView)));
        _navigation.AddPage("Tổng quan", btnDashboard, () => SelectNavButton(btnDashboard, _staffDashboardView));
        _navigation.AddPage("Ca làm việc", btnShift, () => SelectNavButton(btnShift, _staffShiftView));
        _navigation.AddPage("Thông báo", btnNotifications, () => SelectNavButton(btnNotifications, _notificationsView));
        _navigation.AddPage("Trợ lý AI", btnAi, () => SelectNavButton(btnAi, _aiCopilotView));
        _navigation.AddCommand("Hồ sơ", OpenAccountSettings);
        _navigation.SetLogoutAction(Logout);
        _navigation.Attach(this, pnlContent);
        FormClosed += (_, _) => { _clockTimer.Stop(); _clockTimer.Dispose(); };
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
            if (btnBottomLogout != null)
            {
                btnBottomLogout.Text = "";
                btnBottomLogout.ImageAlign = ContentAlignment.MiddleCenter;
                btnBottomLogout.TextAlign = ContentAlignment.MiddleCenter;
                btnBottomLogout.Padding = new Padding(0);
                _toolTip.SetToolTip(btnBottomLogout, "Đăng Xuất");
            }
        }
        else
        {
            pnlSidebar.Width = 230;
            foreach (var kvp in _navTitles)
            {
                var btn = kvp.Key;
                btn.Text = "  " + kvp.Value;
                btn.ImageAlign = ContentAlignment.MiddleLeft;
                btn.TextAlign = ContentAlignment.MiddleLeft;
                btn.Padding = new Padding(16, 0, 0, 0);
                _toolTip.SetToolTip(btn, null);
            }
            if (btnBottomLogout != null)
            {
                btnBottomLogout.Text = "  Đăng Xuất";
                btnBottomLogout.ImageAlign = ContentAlignment.MiddleLeft;
                btnBottomLogout.TextAlign = ContentAlignment.MiddleLeft;
                btnBottomLogout.Padding = new Padding(16, 0, 0, 0);
                _toolTip.SetToolTip(btnBottomLogout, null);
            }
        }
        pnlSidebar.ResumeLayout(true);
    }

    private void OnEmployeeFormResize()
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

        // Header badges responsiveness
        bool showExtraBadges = (w >= 1150);
        if (_badgeShift != null) _badgeShift.Visible = showExtraBadges;
        if (_badgeImport != null) _badgeImport.Visible = showExtraBadges;
        if (_badgeStock != null) _badgeStock.Visible = showExtraBadges;

        if (_lblUser != null)
        {
            if (w < 820)
                _lblUser.Visible = false;
            else
            {
                _lblUser.Visible = true;
                _lblUser.Text = w < 960 ? "👤 Staff" : "👤 Thu Ngân (Staff)";
            }
        }

        if (_lblSystemTitle != null)
        {
            if (w < 780)
                _lblSystemTitle.Text = "KATQ Smart";
            else
                _lblSystemTitle.Text = "KATQ Smart  |  STAFF WORKSTATION";
        }
    }

    private Control CreateTopStatusBadge(string text, Color bg, Color fg)
    {
        var badge = new Panel
        {
            BackColor = bg,
            Margin = new Padding(0, 1, 8, 0),
            Height = 32,
            AutoSize = true,
            MinimumSize = new Size(110, 32),
            Padding = new Padding(12, 6, 12, 6),
            Cursor = Cursors.Default
        };

        badge.Paint += (s, e) =>
        {
            using var p = new Pen(Color.FromArgb(100, fg), 1f);
            e.Graphics.DrawRectangle(p, 0, 0, badge.Width - 1, badge.Height - 1);
        };

        var lbl = new Label
        {
            Text = text,
            Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
            ForeColor = fg,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleCenter,
            BackColor = Color.Transparent,
            AutoSize = true
        };

        badge.Controls.Add(lbl);
        return badge;
    }

    private IconButton CreateNavButton(string name, string text, IconChar icon)
    {
        var btn = new IconButton
        {
            Name = name,
            Dock = DockStyle.Top,
            Height = 46,
            Text = "   " + text,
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
                e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                using var accentBar = new SolidBrush(AppTheme.SidebarAccent);
                e.Graphics.FillRectangle(accentBar, 0, 8, 4, btn.Height - 16);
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
        _lblUser.Text = $"👤 {CurrentSession.FullName} ({CurrentSession.Role})";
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

        // Position popup right below _badgeNotify
        Point btnScreenLocation = _badgeNotify.PointToScreen(Point.Empty);
        int popupX = btnScreenLocation.X + _badgeNotify.Width - popup.Width;
        int popupY = btnScreenLocation.Y + _badgeNotify.Height + 6;
        popup.Location = new Point(popupX, popupY);

        // Border & shadow drawing
        popup.Paint += (s, e) =>
        {
            e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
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
            Text = "🔔 Thông Báo Hệ Thống (Staff)",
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
        if (_notificationsView.Alerts.Count > 0)
        {
            pnlBody.Controls.Clear();
            var alertList = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill, AutoScroll = true, WrapContents = false,
                FlowDirection = FlowDirection.TopDown
            };
            foreach (var alert in _notificationsView.Alerts.OrderByDescending(a => a.IsOutOfStock).ThenBy(a => a.Name))
            {
                alertList.Controls.Add(new Label
                {
                    Text = $"{(alert.IsOutOfStock ? "Hết hàng" : "Tồn thấp")} · {alert.Name}\nTồn {alert.Quantity} / tối thiểu {alert.Minimum} · Nhập {alert.SuggestedImport} {alert.Unit}",
                    ForeColor = alert.IsOutOfStock ? AppTheme.Danger : AppTheme.TextPrimary,
                    Font = AppTheme.FontBody, Size = new Size(300, 58), Padding = new Padding(4)
                });
            }
            pnlBody.Controls.Add(alertList);
        }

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
            _notificationsView.MarkAllRead();
            popup.Close();
            AntdUI.Message.success(this, "Đã đọc và xóa toàn bộ thông báo.");
        };
        pnlBottom.Controls.Add(btnClearAll);

        popup.Controls.Add(pnlBody);
        popup.Controls.Add(pnlBottom);
        popup.Controls.Add(pnlHeader);

        popup.Deactivate += (s, e) => popup.Close();

        _notificationPopup = popup;
        popup.Show(this);
    }

    private void StartHeartbeat()
    {
        var timer = new System.Windows.Forms.Timer { Interval = 60000 };
        timer.Tick += async (s, e) => await SendHeartbeatAsync();
        timer.Start();
        this.FormClosed += (s, e) => timer.Stop();
        _ = SendHeartbeatAsync();
    }

    private async Task SendHeartbeatAsync()
    {
        try
        {
            using var client = new HttpClient { Timeout = TimeSpan.FromSeconds(3) };
            var payload = new
            {
                userId = CurrentSession.UserId,
                workstationName = Environment.MachineName
            };
            var content = new StringContent(System.Text.Json.JsonSerializer.Serialize(payload), System.Text.Encoding.UTF8, "application/json");
            await client.PostAsync($"{AppTheme.ApiBaseUrl}/api/v1/shifts/sessions/heartbeat", content);
        }
        catch { }
    }
}
