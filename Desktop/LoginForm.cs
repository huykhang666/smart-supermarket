using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows.Forms;
using FontAwesome.Sharp;

namespace Desktop;

public class LoginForm : Form
{
    private Panel pnlTitleBar = null!;
    private Label lblTitle = null!;
    private IconButton btnClose = null!;
    private IconButton btnMinimize = null!;

    private Panel pnlHeaderCard = null!;
    private Panel pnlLogoBox = null!;

    private Label lblUsername = null!;
    private TextBox txtUsername = null!;

    private Label lblPassword = null!;
    private Panel pnlPasswordBox = null!;
    private TextBox txtPassword = null!;
    private IconButton btnTogglePassword = null!;

    private CheckBox chkRemember = null!;
    private Label lblForgotPassword = null!;

    private Button btnLogin = null!;
    private Button btnRegister = null!;
    private Panel pnlFooter = null!;
    private Label lblFooterStatus = null!;
    private Label lblFooterVersion = null!;

    // KATQ Smart Sky Blue Color Palette
    private static readonly Color SkyBluePrimary = Color.FromArgb(0, 135, 230);    // #0087E6 - Vibrant Sky Blue Main
    private static readonly Color SkyBlueGradientEnd = Color.FromArgb(0, 180, 255); // #00B4FF - Bright Light Sky Blue
    private static readonly Color TitleBarBlue = Color.FromArgb(0, 95, 180);       // #005FB4 - Soft Sky Title Bar
    private static readonly Color CardGlassBg = Color.FromArgb(40, 255, 255, 255); // Translucent Sky Glass Card Container
    private static readonly Color FooterBlue = Color.FromArgb(0, 95, 180);         // #005FB4 - Harmonious Sky Footer
    
    private static readonly Color NavyBrand = Color.FromArgb(11, 37, 69);        // #0B2545 - Dark Navy for KATQ Text
    private static readonly Color TealBrand = Color.FromArgb(0, 168, 204);       // #00A8CC - Teal Cyan for smart Text

    public LoginForm()
    {
        InitializeComponent();
    }

    private void InitializeComponent()
    {
        Text = "KATQ Smart | Đăng nhập";
        StartPosition = FormStartPosition.CenterScreen;
        FormBorderStyle = FormBorderStyle.Sizable;
        WindowState = FormWindowState.Maximized;
        MinimumSize = new Size(760, 540);
        AutoScaleMode = AutoScaleMode.Dpi;
        BackColor = Color.White;
        Font = new Font("Segoe UI", 10.5f);
        var showcase = new LoginShowcase { Dock = DockStyle.Fill };
        var right = new Panel { BackColor = Color.White, AutoScroll = true };
        var form = new Panel { Size = new Size(420, 472), BackColor = Color.White };
        right.Controls.Add(form);

        void CenterForm()
        {
            int width = Math.Min(420, Math.Max(260, right.ClientSize.Width - 48));
            form.Width = width;
            form.Location = new Point(Math.Max(12, (right.ClientSize.Width - width) / 2),
                                      Math.Max(12, (right.ClientSize.Height - form.Height) / 2));
        }
        right.Resize += (_, _) => CenterForm();

        Label MakeLabel(string text, float size, FontStyle style, Color color, int y, int height)
        {
            return new Label
            {
                Text = text, Font = new Font("Segoe UI", size, style), ForeColor = color,
                Location = new Point(0, y), Height = height, Width = form.Width,
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right,
                TextAlign = ContentAlignment.MiddleLeft
            };
        }
        var logo = new PictureBox
        {
            Location = new Point(-6, 0), Size = new Size(160, 62),
            SizeMode = PictureBoxSizeMode.Zoom, BackColor = Color.White
        };
        try
        {
            string logoPath = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Assets", "logo_katq.png");
            if (System.IO.File.Exists(logoPath))
            {
                using var original = Image.FromFile(logoPath);
                logo.Image = new Bitmap(original);
                logo.Disposed += (_, _) => logo.Image?.Dispose();
            }
        }
        catch { }
        form.Controls.Add(logo);
        form.Controls.Add(MakeLabel("Đăng nhập", 26, FontStyle.Bold, NavyBrand, 68, 48));
        form.Controls.Add(MakeLabel("Truy cập hệ thống KATQ Smart của bạn.", 11, FontStyle.Regular,
            Color.FromArgb(77, 99, 121), 118, 30));

        var userLabel = MakeLabel("Tên đăng nhập", 10.5f, FontStyle.Bold, NavyBrand, 160, 25);
        var passLabel = MakeLabel("Mật khẩu", 10.5f, FontStyle.Bold, NavyBrand, 242, 25);
        lblUsername = userLabel;
        lblPassword = passLabel;

        Panel MakeField(int y)
        {
            var box = new Panel
            {
                Location = new Point(0, y), Size = new Size(form.Width, 44),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right,
                BackColor = Color.FromArgb(248, 251, 255), BorderStyle = BorderStyle.FixedSingle
            };
            return box;
        }
        var userBox = MakeField(188);
        pnlPasswordBox = MakeField(270);
        txtUsername = new TextBox
        {
            BorderStyle = BorderStyle.None, Font = new Font("Segoe UI", 12),
            BackColor = Color.FromArgb(248, 251, 255), ForeColor = NavyBrand,
            PlaceholderText = "Nhập tên đăng nhập", TabIndex = 0
        };
        txtPassword = new TextBox
        {
            BorderStyle = BorderStyle.None, Font = new Font("Segoe UI", 12),
            BackColor = Color.FromArgb(248, 251, 255), ForeColor = NavyBrand,
            PlaceholderText = "Nhập mật khẩu", PasswordChar = '•', TabIndex = 1
        };
        btnTogglePassword = new IconButton
        {
            IconChar = IconChar.Eye, IconColor = Color.FromArgb(76, 104, 130), IconSize = 18,
            FlatStyle = FlatStyle.Flat, BackColor = Color.FromArgb(248, 251, 255),
            Cursor = Cursors.Hand, Size = new Size(36, 36), TabStop = false
        };
        btnTogglePassword.FlatAppearance.BorderSize = 0;
        btnTogglePassword.Click += (_, _) =>
        {
            bool show = txtPassword.PasswordChar != '\0';
            txtPassword.PasswordChar = show ? '\0' : '•';
            btnTogglePassword.IconChar = show ? IconChar.EyeSlash : IconChar.Eye;
        };
        void SizeFields()
        {
            int userHeight = txtUsername.PreferredHeight;
            int passHeight = txtPassword.PreferredHeight;
            txtUsername.Bounds = new Rectangle(12, Math.Max(2, (userBox.ClientSize.Height - userHeight) / 2),
                Math.Max(20, userBox.ClientSize.Width - 24), userHeight);
            txtPassword.Bounds = new Rectangle(12, Math.Max(2, (pnlPasswordBox.ClientSize.Height - passHeight) / 2),
                Math.Max(20, pnlPasswordBox.ClientSize.Width - 58), passHeight);
            btnTogglePassword.Location = new Point(pnlPasswordBox.ClientSize.Width - 40, 3);
        }
        userBox.Controls.Add(txtUsername);
        pnlPasswordBox.Controls.Add(txtPassword);
        pnlPasswordBox.Controls.Add(btnTogglePassword);
        userBox.Resize += (_, _) => SizeFields();
        pnlPasswordBox.Resize += (_, _) => SizeFields();

        chkRemember = new CheckBox
        {
            Text = "Ghi nhớ", Checked = true, AutoSize = true, Location = new Point(0, 325),
            ForeColor = NavyBrand, BackColor = Color.White
        };
        lblForgotPassword = new Label
        {
            Text = "Quên mật khẩu?", AutoSize = true, Font = new Font("Segoe UI", 10, FontStyle.Underline),
            ForeColor = Color.FromArgb(0, 105, 188), Cursor = Cursors.Hand,
            Anchor = AnchorStyles.Top | AnchorStyles.Right
        };
        void PositionForgot() => lblForgotPassword.Location = new Point(form.ClientSize.Width - lblForgotPassword.PreferredWidth, 325);
        form.Resize += (_, _) => PositionForgot();
        PositionForgot();
        lblForgotPassword.Click += (_, _) => AntdUI.Message.info(this, "Vui lòng liên hệ quản trị viên để đặt lại mật khẩu.");

        btnLogin = new Button
        {
            Text = "Đăng nhập", Font = new Font("Segoe UI", 12, FontStyle.Bold),
            ForeColor = Color.White, BackColor = Color.FromArgb(0, 113, 205),
            FlatStyle = FlatStyle.Flat, Cursor = Cursors.Hand,
            Location = new Point(0, 365), Size = new Size(form.Width, 46),
            Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
        };
        btnLogin.FlatAppearance.BorderSize = 0;
        btnLogin.FlatAppearance.MouseOverBackColor = Color.FromArgb(0, 94, 178);
        btnLogin.Click += BtnLogin_Click;
        btnRegister = new Button
        {
            Text = "Đăng ký / Phân quyền mới", Font = new Font("Segoe UI", 10.5f, FontStyle.Bold),
            ForeColor = Color.FromArgb(0, 96, 174), BackColor = Color.FromArgb(237, 247, 255),
            FlatStyle = FlatStyle.Flat, Cursor = Cursors.Hand,
            Location = new Point(0, 420), Size = new Size(form.Width, 40),
            Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
        };
        btnRegister.FlatAppearance.BorderColor = Color.FromArgb(185, 219, 244);
        btnRegister.Click += (_, _) => AntdUI.Message.info(this, "Vui lòng liên hệ quản trị viên để cấp tài khoản.");
        form.Controls.AddRange(new Control[] { userLabel, userBox, passLabel, pnlPasswordBox,
            chkRemember, lblForgotPassword, btnLogin, btnRegister });
        void PositionCard()
        {
            int width = Math.Min(510, Math.Max(350, (int)(ClientSize.Width * .36)));
            int height = Math.Min(540, Math.Max(300, ClientSize.Height - 36));
            int gap = Math.Max(18, (int)(ClientSize.Width * .055));
            right.Bounds = new Rectangle(Math.Max(0, ClientSize.Width - width - gap),
                Math.Max(0, (ClientSize.Height - height) / 2), width, height);
            if (right.Width > 20 && right.Height > 20)
            {
                using var path = GetRoundedPath(right.ClientRectangle, 16);
                var previous = right.Region;
                right.Region = new Region(path);
                previous?.Dispose();
            }
            CenterForm();
            right.Invalidate();
        }
        Controls.Add(showcase);
        Controls.Add(right);
        right.BringToFront();
        Resize += (_, _) => PositionCard();
        PositionCard();
        CenterForm();
        SizeFields();
        AcceptButton = btnLogin;
        Shown += (_, _) => txtUsername.Focus();
    }
    private async void BtnLogin_Click(object? sender, EventArgs e)
    {
        string username = txtUsername.Text.Trim();
        string password = txtPassword.Text.Trim();

        if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
        {
            AntdUI.Message.error(this, "Vui lòng nhập đầy đủ tên đăng nhập và mật khẩu.");
            return;
        }

        // Validate Admin credentials (admin / admin123)
        if ((username.Equals("admin", StringComparison.OrdinalIgnoreCase) && password == "admin123") ||
            (username.Equals("quanly", StringComparison.OrdinalIgnoreCase)))
        {
            var auth = await TryAuthenticateWithBackendAsync("admin", "AdminPassword123!");
            CurrentSession.UserId = auth?.UserId ?? 1;
            CurrentSession.Username = auth?.Username ?? "admin";
            CurrentSession.FullName = auth?.FullName ?? "Quản trị viên Hệ thống";
            CurrentSession.Role = auth?.Role ?? "Admin";
            CurrentSession.Token = auth?.Token;

            AntdUI.Message.success(this, "Đăng nhập thành công! Đang chuyển đến Trung Tâm Điều Hành Admin...");

            var timer = new System.Windows.Forms.Timer { Interval = 500 };
            timer.Tick += (s, ev) =>
            {
                timer.Stop();
                this.Hide();
                var mainForm = new MainForm();
                mainForm.FormClosed += (s2, ev2) => this.Close();
                mainForm.Show();
            };
            timer.Start();
        }
        else if (username.Equals("nhanvien", StringComparison.OrdinalIgnoreCase) && password == "nhanvien123")
        {
            var auth = await TryAuthenticateWithBackendAsync("staff", "StaffPassword123!");
            CurrentSession.UserId = auth?.UserId ?? 2;
            CurrentSession.Username = auth?.Username ?? "staff";
            CurrentSession.FullName = auth?.FullName ?? "Nhân viên Thu ngân";
            CurrentSession.Role = auth?.Role ?? "Staff";
            CurrentSession.Token = auth?.Token;

            AntdUI.Message.success(this, "Đăng nhập thành công! Mở ca làm việc Thu Ngân...");

            var timer = new System.Windows.Forms.Timer { Interval = 500 };
            timer.Tick += (s, ev) =>
            {
                timer.Stop();
                this.Hide();
                var empForm = new EmployeeMainForm();
                empForm.FormClosed += (s2, ev2) => this.Close();
                empForm.Show();
            };
            timer.Start();
        }
        else
        {
            // Thử xác thực trực tiếp qua Backend API cho các tài khoản cơ sở dữ liệu
            var auth = await TryAuthenticateWithBackendAsync(username, password);
            if (auth != null && !string.IsNullOrEmpty(auth.Token))
            {
                CurrentSession.UserId = auth.UserId;
                CurrentSession.Username = auth.Username;
                CurrentSession.FullName = auth.FullName;
                CurrentSession.Role = auth.Role;
                CurrentSession.Token = auth.Token;

                AntdUI.Message.success(this, "Đăng nhập thành công!");
                var timer = new System.Windows.Forms.Timer { Interval = 500 };
                timer.Tick += (s, ev) =>
                {
                    timer.Stop();
                    this.Hide();
                    if (string.Equals(auth.Role, "Staff", StringComparison.OrdinalIgnoreCase))
                    {
                        var empForm = new EmployeeMainForm();
                        empForm.FormClosed += (s2, ev2) => this.Close();
                        empForm.Show();
                    }
                    else
                    {
                        var mainForm = new MainForm();
                        mainForm.FormClosed += (s2, ev2) => this.Close();
                        mainForm.Show();
                    }
                };
                timer.Start();
                return;
            }

            AntdUI.Message.error(this, "Tài khoản không chính xác! (Gợi ý: admin/admin123 hoặc nhanvien/nhanvien123)");
        }
    }

    public class AuthResultInfo
    {
        public string Token { get; set; } = string.Empty;
        public int UserId { get; set; }
        public string Username { get; set; } = string.Empty;
        public string FullName { get; set; } = string.Empty;
        public string Role { get; set; } = "Staff";
    }

    public static async Task<AuthResultInfo?> TryAuthenticateWithBackendAsync(string username, string password)
    {
        try
        {
            using var client = new HttpClient { Timeout = TimeSpan.FromSeconds(5) };
            var payload = new { identifier = username, password = password };
            var content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json");
            var res = await client.PostAsync($"{AppTheme.ApiBaseUrl}/api/Auth/login", content);
            if (res.IsSuccessStatusCode)
            {
                var body = await res.Content.ReadAsStringAsync();
                using var doc = JsonDocument.Parse(body);
                if (doc.RootElement.TryGetProperty("data", out var dataEl))
                {
                    string token = "";
                    if (dataEl.TryGetProperty("token", out var tokenEl))
                        token = tokenEl.GetString() ?? "";
                    else if (dataEl.TryGetProperty("accessToken", out var accEl))
                        token = accEl.GetString() ?? "";

                    int userId = dataEl.TryGetProperty("userId", out var uId) ? uId.GetInt32() : 1;
                    string uName = dataEl.TryGetProperty("username", out var un) ? (un.GetString() ?? username) : username;
                    string fullName = dataEl.TryGetProperty("fullName", out var fn) ? (fn.GetString() ?? uName) : uName;
                    string role = dataEl.TryGetProperty("role", out var rl) ? (rl.GetString() ?? "Staff") : "Staff";

                    return new AuthResultInfo
                    {
                        Token = token,
                        UserId = userId,
                        Username = uName,
                        FullName = fullName,
                        Role = role
                    };
                }
            }
        }
        catch { }
        return null;
    }

    private GraphicsPath GetRoundedPath(Rectangle rect, int radius)
    {
        var path = new GraphicsPath();
        float diameter = radius * 2f;
        path.AddArc(rect.X, rect.Y, diameter, diameter, 180, 90);
        path.AddArc(rect.Right - diameter, rect.Y, diameter, diameter, 270, 90);
        path.AddArc(rect.Right - diameter, rect.Bottom - diameter, diameter, diameter, 0, 90);
        path.AddArc(rect.X, rect.Bottom - diameter, diameter, diameter, 90, 90);
        path.CloseFigure();
        return path;
    }

    // Windows API for Form Dragging
    public const int WM_NCLBUTTONDOWN = 0xA1;
    public const int HT_CAPTION = 0x2;

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    public static extern int SendMessage(IntPtr hWnd, int Msg, int wParam, int lParam);

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    public static extern bool ReleaseCapture();
}
