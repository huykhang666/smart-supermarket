using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace Desktop;

// Shared desktop menu and status bar for the two WinForms workspaces.
internal sealed class DesktopNavigation
{
    public MenuStrip Menu { get; }
    private readonly StatusStrip _status;
    private readonly ToolStripStatusLabel _page;
    private readonly Dictionary<Control, ToolStripMenuItem> _pages = new();
    private readonly Panel _header;
    private readonly Label _clock;
    private readonly System.Windows.Forms.Timer _clockTimer;
    private Action? _logoutAction;

    public DesktopNavigation(string workspace)
    {
        Menu = new MenuStrip
        {
            Dock = DockStyle.Top, Font = AppTheme.FontBodyBold,
            BackColor = AppTheme.SurfaceWhite, ForeColor = AppTheme.TextPrimary,
            Padding = new Padding(12, 5, 8, 5), GripStyle = ToolStripGripStyle.Hidden,
            AccessibleName = "Điều hướng ứng dụng"
        };
        Menu.Renderer = new NavigationRenderer();
        _header = new Panel { Dock = DockStyle.Top, Height = 56, BackColor = Color.FromArgb(227, 245, 255) };
        _header.Paint += (_, e) =>
        {
            if (_header.Width < 2 || _header.Height < 2) return;
            using var fill = new LinearGradientBrush(_header.ClientRectangle, Color.FromArgb(207, 237, 255),
                Color.FromArgb(244, 251, 255), LinearGradientMode.Horizontal);
            e.Graphics.FillRectangle(fill, _header.ClientRectangle);
        };
        var brand = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill, BackColor = Color.Transparent, WrapContents = false,
            Padding = new Padding(16, 10, 0, 0)
        };
        var icon = new PictureBox
        {
            Image = CreateBrandIcon(), Size = new Size(30, 30), SizeMode = PictureBoxSizeMode.CenterImage,
            Margin = new Padding(0, 2, 10, 0), BackColor = Color.Transparent
        };
        icon.Disposed += (_, _) => icon.Image?.Dispose();
        brand.Controls.Add(icon);
        brand.Controls.Add(new Label
        {
            Text = "KATQ Smart", Font = AppTheme.FontH2, ForeColor = AppTheme.Primary,
            AutoSize = true, Margin = new Padding(0, 3, 12, 0), BackColor = Color.Transparent
        });
        brand.Controls.Add(new Label
        {
            Text = workspace, Font = AppTheme.FontCaption, ForeColor = AppTheme.TextSecondary,
            AutoSize = true, Margin = new Padding(0, 6, 0, 0), BackColor = Color.Transparent
        });
        var actions = new FlowLayoutPanel
        {
            Dock = DockStyle.Right, AutoSize = true, WrapContents = false,
            BackColor = Color.Transparent, Padding = new Padding(0, 8, 16, 0)
        };
        _clock = new Label
        {
            AutoSize = true, Font = AppTheme.FontBodyBold, ForeColor = AppTheme.TextPrimary,
            BackColor = Color.Transparent, Margin = new Padding(8, 8, 16, 0)
        };
        var logout = new Button
        {
            Text = "Đăng xuất", AutoSize = true, MinimumSize = new Size(100, 36),
            Font = AppTheme.FontBodyBold, ForeColor = Color.White, BackColor = Color.FromArgb(190, 40, 45),
            FlatStyle = FlatStyle.Flat, Padding = new Padding(12, 3, 12, 3), Margin = Padding.Empty,
            Cursor = Cursors.Hand, AccessibleName = "Đăng xuất"
        };
        logout.FlatAppearance.BorderSize = 0;
        logout.FlatAppearance.MouseOverBackColor = Color.FromArgb(160, 30, 35);
        logout.Click += (_, _) => _logoutAction?.Invoke();
        actions.Controls.Add(_clock);
        actions.Controls.Add(logout);
        _header.Controls.Add(brand);
        _header.Controls.Add(actions);
        _clockTimer = new System.Windows.Forms.Timer { Interval = 1000 };
        void UpdateClock() => _clock.Text = DateTime.Now.ToString("HH:mm:ss  ·  dd/MM/yyyy");
        UpdateClock();
        _clockTimer.Tick += (_, _) => UpdateClock();
        _status = new StatusStrip
        {
            Dock = DockStyle.Bottom, BackColor = AppTheme.SurfaceWhite,
            ForeColor = AppTheme.TextSecondary, Font = AppTheme.FontCaption,
            SizingGrip = true, Padding = new Padding(12, 3, 8, 3)
        };
        _page = new ToolStripStatusLabel("Tổng quan");
        _status.Items.Add(_page);
        _status.Items.Add(new ToolStripStatusLabel { Spring = true });
        _status.Items.Add(new ToolStripStatusLabel(workspace));
    }

    public void AddGroup(string title, params (string Title, Control Key, Action Open)[] pages)
    {
        var group = CreateItem(title);
        foreach (var page in pages) group.DropDownItems.Add(CreatePage(page.Title, page.Key, page.Open));
        Menu.Items.Add(group);
    }

    public void AddPage(string title, Control key, Action open) => Menu.Items.Add(CreatePage(title, key, open));

    public void AddCommand(string title, Action action)
    {
        var item = CreateItem(title);
        item.Click += (_, _) => action();
        Menu.Items.Add(item);
    }

    public void SetLogoutAction(Action action) => _logoutAction = action;

    private ToolStripMenuItem CreatePage(string title, Control key, Action open)
    {
        var item = CreateItem(title);
        _pages[key] = item;
        item.Click += (_, _) => open();
        return item;
    }

    private static ToolStripMenuItem CreateItem(string title) => new(title)
    {
        Font = AppTheme.FontBodyBold, ForeColor = AppTheme.TextPrimary,
        Padding = new Padding(10, 5, 10, 5)
    };

    public void SetActive(Control key)
    {
        foreach (var item in _pages.Values) item.Checked = false;
        foreach (ToolStripItem item in Menu.Items) item.Tag = null;
        if (_pages.TryGetValue(key, out var selected))
        {
            selected.Checked = true;
            if (selected.Owner is ToolStripDropDown dropDown && dropDown.OwnerItem is { } group)
                group.Tag = true;
            else selected.Tag = true;
            _page.Text = selected.Text.Replace("&", "");
        }
        Menu.Invalidate();
    }

    public void Attach(Form form, Panel content)
    {
        form.MainMenuStrip = Menu;
        form.Controls.Add(content);
        form.Controls.Add(_status);
        form.Controls.Add(Menu);
        form.Controls.Add(_header);
        form.VisibleChanged += (_, _) =>
        {
            if (form.Visible) _clockTimer.Start();
            else _clockTimer.Stop();
        };
        form.Disposed += (_, _) => { _clockTimer.Stop(); _clockTimer.Dispose(); };
    }

    private static Bitmap CreateBrandIcon()
    {
        var icon = new Bitmap(30, 30);
        using var g = Graphics.FromImage(icon);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        using var fill = new SolidBrush(AppTheme.Primary);
        using var shape = AppTheme.GetRoundedPath(new Rectangle(0, 0, 29, 29), 7);
        g.FillPath(fill, shape);
        using var pen = new Pen(Color.White, 1.8f) { LineJoin = LineJoin.Round };
        g.DrawRectangle(pen, 8, 12, 14, 11);
        g.DrawArc(pen, 11, 7, 8, 10, 180, 180);
        return icon;
    }

    private sealed class NavigationRenderer : ToolStripProfessionalRenderer
    {
        protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e)
        {
            e.Graphics.Clear(AppTheme.SurfaceWhite);
        }

        protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e)
        {
            if (e.ToolStrip is not MenuStrip) { base.OnRenderToolStripBorder(e); return; }
            using var pen = new Pen(AppTheme.BorderLight);
            e.Graphics.DrawLine(pen, 0, e.ToolStrip.Height - 1, e.ToolStrip.Width, e.ToolStrip.Height - 1);
        }

        protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e)
        {
            if (e.Item is not ToolStripMenuItem) { base.OnRenderMenuItemBackground(e); return; }
            bool active = e.Item.Tag is true;
            if (!e.Item.Selected && !active && !e.Item.Pressed) return;
            var bounds = new Rectangle(2, 2, e.Item.Width - 5, e.Item.Height - 5);
            if (bounds.Width < 8 || bounds.Height < 8) return;
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using var path = AppTheme.GetRoundedPath(bounds, 6);
            using var fill = new SolidBrush(active ? AppTheme.PrimarySubtle : Color.FromArgb(239, 245, 253));
            e.Graphics.FillPath(fill, path);
            if (active && !e.Item.IsOnDropDown)
            {
                using var pen = new Pen(AppTheme.Primary, 2);
                e.Graphics.DrawLine(pen, 10, bounds.Bottom - 1, bounds.Right - 8, bounds.Bottom - 1);
            }
        }
    }
}
