using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace Desktop.Views;

/// <summary>Self-service profile and password settings backed by the authenticated API.</summary>
public sealed class AccountSettingsForm : Form
{
    private sealed class ProfileModel
    {
        public string Username { get; set; } = string.Empty;
        public string FullName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string PhoneNumber { get; set; } = string.Empty;
        public string Role { get; set; } = string.Empty;
    }

    private readonly HttpClient _client = new() { Timeout = TimeSpan.FromSeconds(10) };
    private readonly TextBox _fullName = new();
    private readonly TextBox _email = new();
    private readonly TextBox _phone = new();
    private readonly TextBox _username = new();
    private readonly TextBox _role = new();
    private readonly TextBox _oldPassword = new();
    private readonly TextBox _newPassword = new();
    private readonly TextBox _confirmPassword = new();
    private readonly Label _status = new();
    private readonly BindingSource _profileBinding = new();
    private readonly ProfileModel _profile = new();

    public AccountSettingsForm()
    {
        Text = "Tài khoản của tôi";
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ClientSize = new Size(620, 510);
        Font = new Font("Segoe UI", 10F);
        BackColor = Color.White;

        _client.BaseAddress = new Uri(AppTheme.ApiBaseUrl.TrimEnd('/') + "/");
        _profileBinding.DataSource = _profile;
        if (!string.IsNullOrWhiteSpace(CurrentSession.Token))
            _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", CurrentSession.Token);

        var title = new Label { Text = "Hồ sơ & bảo mật", Font = new Font("Segoe UI", 18F, FontStyle.Bold), ForeColor = Color.FromArgb(11, 37, 69), AutoSize = true, Location = new Point(24, 18) };
        var tabs = new TabControl { Location = new Point(24, 62), Size = new Size(572, 380), Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right };
        var profileTab = new TabPage("Thông tin hồ sơ") { Padding = new Padding(14) };
        var passwordTab = new TabPage("Đổi mật khẩu") { Padding = new Padding(14) };
        tabs.TabPages.Add(profileTab);
        tabs.TabPages.Add(passwordTab);

        BuildProfileTab(profileTab);
        BuildPasswordTab(passwordTab);
        _status.SetBounds(26, 455, 460, 30);
        _status.ForeColor = Color.FromArgb(80, 90, 100);
        Controls.AddRange(new Control[] { title, tabs, _status });
        Shown += async (_, _) => await LoadProfileAsync();
        FormClosed += (_, _) => _client.Dispose();
    }

    private void BuildProfileTab(Control tab)
    {
        AddField(tab, "Tên đăng nhập", _username, 18, 20, readOnly: true);
        AddField(tab, "Họ và tên", _fullName, 18, 82);
        AddField(tab, "Email", _email, 18, 144);
        AddField(tab, "Số điện thoại", _phone, 18, 206);
        AddField(tab, "Vai trò", _role, 18, 268, readOnly: true);
        var save = new Button { Text = "Lưu hồ sơ", Size = new Size(130, 36), Location = new Point(390, 306), BackColor = Color.FromArgb(0, 120, 215), ForeColor = Color.White, FlatStyle = FlatStyle.Flat };
        BindProfileFields();
        save.Click += async (_, _) => await SaveProfileAsync();
        tab.Controls.Add(save);
    }

    private void BuildPasswordTab(Control tab)
    {
        AddField(tab, "Mật khẩu hiện tại", _oldPassword, 18, 42, password: true);
        AddField(tab, "Mật khẩu mới (ít nhất 6 ký tự)", _newPassword, 18, 112, password: true);
        AddField(tab, "Nhập lại mật khẩu mới", _confirmPassword, 18, 182, password: true);
        var change = new Button { Text = "Đổi mật khẩu", Size = new Size(140, 36), Location = new Point(380, 250), BackColor = Color.FromArgb(0, 120, 215), ForeColor = Color.White, FlatStyle = FlatStyle.Flat };
        change.Click += async (_, _) => await ChangePasswordAsync();
        tab.Controls.Add(change);
    }

    private static void AddField(Control parent, string label, TextBox box, int x, int y, bool readOnly = false, bool password = false)
    {
        parent.Controls.Add(new Label { Text = label, AutoSize = true, Location = new Point(x, y + 2) });
        box.SetBounds(x + 205, y - 2, 310, 28);
        box.ReadOnly = readOnly;
        box.UseSystemPasswordChar = password;
        parent.Controls.Add(box);
    }

    private async Task LoadProfileAsync()
    {
        try
        {
            using var response = await _client.GetAsync("api/Auth/profile");
            var json = await response.Content.ReadAsStringAsync();
            if (!response.IsSuccessStatusCode) { SetStatus(ReadMessage(json, "Không tải được hồ sơ."), true); return; }
            using var doc = JsonDocument.Parse(json);
            var data = doc.RootElement.GetProperty("data");
            _profile.Username = GetString(data, "username", CurrentSession.Username);
            _profile.FullName = GetString(data, "fullName", CurrentSession.FullName);
            _profile.Email = GetString(data, "email", "");
            _profile.PhoneNumber = GetString(data, "phoneNumber", "");
            _profile.Role = GetString(data, "role", CurrentSession.Role);
            _profileBinding.ResetBindings(false);
            SetStatus("Đã tải hồ sơ tài khoản.");
        }
        catch (Exception ex) { SetStatus($"Không kết nối được API: {ex.Message}", true); }
    }

    private async Task SaveProfileAsync()
    {
        var name = _fullName.Text.Trim();
        if (name.Length < 2) { SetStatus("Họ và tên cần ít nhất 2 ký tự.", true); _fullName.Focus(); return; }
        if (!string.IsNullOrWhiteSpace(_email.Text) && !System.Net.Mail.MailAddress.TryCreate(_email.Text.Trim(), out _))
        { SetStatus("Email không hợp lệ.", true); _email.Focus(); return; }
        try
        {
            _profileBinding.EndEdit();
            var payload = new { fullName = _profile.FullName.Trim(), email = _profile.Email.Trim(), phoneNumber = _profile.PhoneNumber.Trim() };
            using var response = await _client.PutAsync("api/Auth/profile", JsonContent(payload));
            var json = await response.Content.ReadAsStringAsync();
            if (!response.IsSuccessStatusCode) { SetStatus(ReadMessage(json, "Cập nhật hồ sơ thất bại."), true); return; }
            CurrentSession.FullName = _profile.FullName.Trim();
            SetStatus("Đã lưu hồ sơ thành công.");
        }
        catch (Exception ex) { SetStatus($"Không kết nối được API: {ex.Message}", true); }
    }

    private async Task ChangePasswordAsync()
    {
        if (string.IsNullOrWhiteSpace(_oldPassword.Text)) { SetStatus("Nhập mật khẩu hiện tại.", true); _oldPassword.Focus(); return; }
        if (_newPassword.Text.Length < 6) { SetStatus("Mật khẩu mới cần ít nhất 6 ký tự.", true); _newPassword.Focus(); return; }
        if (_newPassword.Text != _confirmPassword.Text) { SetStatus("Hai mật khẩu mới không trùng nhau.", true); _confirmPassword.Focus(); return; }
        try
        {
            using var response = await _client.PostAsync("api/Auth/change-password", JsonContent(new { oldPassword = _oldPassword.Text, newPassword = _newPassword.Text }));
            var json = await response.Content.ReadAsStringAsync();
            if (!response.IsSuccessStatusCode) { SetStatus(ReadMessage(json, "Đổi mật khẩu thất bại."), true); return; }
            _oldPassword.Clear(); _newPassword.Clear(); _confirmPassword.Clear();
            SetStatus("Đổi mật khẩu thành công.");
        }
        catch (Exception ex) { SetStatus($"Không kết nối được API: {ex.Message}", true); }
    }

    private void BindProfileFields()
    {
        _username.DataBindings.Add(nameof(TextBox.Text), _profileBinding, nameof(ProfileModel.Username), true, DataSourceUpdateMode.OnPropertyChanged);
        _fullName.DataBindings.Add(nameof(TextBox.Text), _profileBinding, nameof(ProfileModel.FullName), true, DataSourceUpdateMode.OnPropertyChanged);
        _email.DataBindings.Add(nameof(TextBox.Text), _profileBinding, nameof(ProfileModel.Email), true, DataSourceUpdateMode.OnPropertyChanged);
        _phone.DataBindings.Add(nameof(TextBox.Text), _profileBinding, nameof(ProfileModel.PhoneNumber), true, DataSourceUpdateMode.OnPropertyChanged);
        _role.DataBindings.Add(nameof(TextBox.Text), _profileBinding, nameof(ProfileModel.Role), true, DataSourceUpdateMode.OnPropertyChanged);
    }

    private static StringContent JsonContent(object value) => new(JsonSerializer.Serialize(value), Encoding.UTF8, "application/json");
    private static string GetString(JsonElement data, string name, string fallback) => data.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() ?? fallback : fallback;
    private static string ReadMessage(string json, string fallback)
    {
        try { using var doc = JsonDocument.Parse(json); if (doc.RootElement.TryGetProperty("message", out var msg)) return msg.GetString() ?? fallback; }
        catch { }
        return fallback;
    }
    private void SetStatus(string text, bool error = false) { _status.Text = text; _status.ForeColor = error ? Color.Firebrick : Color.FromArgb(0, 110, 70); }
}
