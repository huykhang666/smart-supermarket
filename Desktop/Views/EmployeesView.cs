using System;
using System.Drawing;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows.Forms;
using FontAwesome.Sharp;

namespace Desktop.Views;

public class EmployeesView : UserControl
{
    private TabControl tabControl = null!;
    private TabPage tabEmployees = null!;
    private TabPage tabLiveWorkstations = null!;
    private TabPage tabShifts = null!;
    private TabPage tabAttendance = null!;

    private DataGridView dgvEmployees = null!;
    private DataGridView dgvLiveWorkstations = null!;
    private DataGridView dgvShifts = null!;
    private DataGridView dgvAttendance = null!;
    private Button btnRefresh = null!;
    private Label lblLoadStatus = null!;
    private readonly System.Collections.Generic.Dictionary<DataGridView, Label> _emptyStates = new();

    public EmployeesView()
    {
        InitializeComponent();
        _ = LoadSampleData();
    }

    private void InitializeComponent()
    {
        this.Dock = DockStyle.Fill;
        this.BackColor = AppTheme.BackgroundGray;
        this.Padding = new Padding(24);

        var pnlHeader = new Panel
        {
            Dock = DockStyle.Top,
            Height = 64,
            BackColor = Color.Transparent
        };

        var lblTitle = new Label
        {
            Text = "Nhân viên và ca trực",
            Font = AppTheme.FontH1,
            ForeColor = AppTheme.TextPrimary,
            Dock = DockStyle.Fill,
            AutoEllipsis = true,
            TextAlign = ContentAlignment.MiddleLeft
        };

        var pnlHeaderRight = new FlowLayoutPanel
        {
            Dock = DockStyle.Right,
            AutoSize = true,
            FlowDirection = FlowDirection.RightToLeft,
            BackColor = Color.Transparent,
            Padding = new Padding(0, 8, 0, 0),
            WrapContents = false
        };

        lblLoadStatus = new Label
        {
            Text = "",
            AutoSize = true,
            Font = AppTheme.FontCaption,
            ForeColor = AppTheme.TextSecondary,
            Margin = new Padding(0, 8, 12, 0)
        };

        var btnAddEmployee = new Button
        {
            Text = "＋ Cấp tài khoản",
            Margin = Padding.Empty,
            Size = new Size(190, 38),
            Cursor = Cursors.Hand
        };
        AppTheme.ApplyPrimaryButton(btnAddEmployee);
        btnAddEmployee.Click += async (s, e) => {
            var form = new AddEmployeeForm(new HttpClient(), AppTheme.ApiBaseUrl);
            if (form.ShowDialog() == DialogResult.OK)
            {
                await LoadSampleData(); // Reload grid
            }
        };

        btnRefresh = new Button
        {
            Text = "Làm mới",
            Size = new Size(110, 38),
            Cursor = Cursors.Hand,
            Margin = new Padding(0, 0, 10, 0)
        };
        AppTheme.ApplySecondaryButton(btnRefresh);
        btnRefresh.Click += async (s, e) => await LoadSampleData();

        AppTheme.FitToolbarButton(btnAddEmployee);
        AppTheme.FitToolbarButton(btnRefresh);
        pnlHeaderRight.Controls.Add(btnAddEmployee);
        pnlHeaderRight.Controls.Add(btnRefresh);
        pnlHeaderRight.Controls.Add(lblLoadStatus);

        pnlHeader.Controls.Add(lblTitle);
        void ArrangeHeader()
        {
            int actionWidth = btnAddEmployee.PreferredSize.Width + btnRefresh.PreferredSize.Width
                + lblLoadStatus.PreferredSize.Width + btnRefresh.Margin.Horizontal + lblLoadStatus.Margin.Horizontal;
            bool stacked = pnlHeader.Width < lblTitle.PreferredSize.Width + actionWidth + 24;
            pnlHeaderRight.Dock = stacked ? DockStyle.Bottom : DockStyle.Right;
            pnlHeaderRight.WrapContents = stacked;
            int barHeight = pnlHeaderRight.GetPreferredSize(new Size(pnlHeader.Width, 0)).Height;
            pnlHeader.Height = stacked ? barHeight + lblTitle.Font.Height + 12 : Math.Max(64, barHeight);
        }
        pnlHeader.ClientSizeChanged += (_, _) =>
        {
            if (pnlHeader.Width > 0) ArrangeHeader();
        };
        lblLoadStatus.TextChanged += (_, _) => ArrangeHeader();
        pnlHeader.Controls.Add(pnlHeaderRight);

        // TabControl
        tabControl = new TabControl
        {
            Dock = DockStyle.Fill,
            Font = AppTheme.FontBodyBold
        };

        tabLiveWorkstations = new TabPage("🖥️ Giám sát POS");
        tabEmployees = new TabPage("📋 Danh sách nhân viên");
        tabShifts = new TabPage("⏰ Quản lý ca trực");
        tabAttendance = new TabPage("⏱️ Bảng chấm công");

        // Grid 1: Live Workstations
        dgvLiveWorkstations = CreateStyledGrid();
        dgvLiveWorkstations.Columns.Add("Status", "Trạng Thái");
        dgvLiveWorkstations.Columns.Add("FullName", "Nhân Viên");
        dgvLiveWorkstations.Columns.Add("Role", "Chức Vụ");
        dgvLiveWorkstations.Columns.Add("Machine", "Trạm POS / Máy Tính");
        dgvLiveWorkstations.Columns.Add("IP", "Địa Chỉ IP");
        dgvLiveWorkstations.Columns.Add("LoginTime", "Giờ Đăng Nhập / Vào Ca");
        dgvLiveWorkstations.Columns.Add("ShiftName", "Ca Đang Trực");
        dgvLiveWorkstations.Columns.Add("OrdersCount", "Số Đơn Đã Bán");
        dgvLiveWorkstations.Columns.Add("Revenue", "Doanh Thu Ca Realtime");
        AddGridWithEmptyState(tabLiveWorkstations, dgvLiveWorkstations, "Chưa có trạm POS hoặc nhân viên đang trực tuyến.");

        // Grid 2: Employees
        dgvEmployees = CreateStyledGrid();
        dgvEmployees.Columns.Add("Code", "Mã NV");
        dgvEmployees.Columns.Add("FullName", "Họ & Tên");
        dgvEmployees.Columns.Add("Phone", "Số Điện Thoại");
        dgvEmployees.Columns.Add("Role", "Chức Vụ / Quyền");
        dgvEmployees.Columns.Add("Shift", "Ca Trực Phân Công");
        dgvEmployees.Columns.Add("Department", "Phòng Ban");
        dgvEmployees.Columns.Add("Status", "Trạng Thái");
        AddGridWithEmptyState(tabEmployees, dgvEmployees, "Chưa có nhân viên. Bấm ‘Cấp tài khoản’ để thêm.");

        // Grid 3: Shifts
        dgvShifts = CreateStyledGrid();
        dgvShifts.Columns.Add("Code", "Mã Ca");
        dgvShifts.Columns.Add("Name", "Tên Ca Trực");
        dgvShifts.Columns.Add("StartTime", "Giờ Bắt Đầu");
        dgvShifts.Columns.Add("EndTime", "Giờ Kết Thúc");
        dgvShifts.Columns.Add("Break", "Thời Gian Nghỉ");
        dgvShifts.Columns.Add("Status", "Trạng Thái");
        AddGridWithEmptyState(tabShifts, dgvShifts, "Chưa có ca trực trong hệ thống.");

        // Grid 4: Attendance
        dgvAttendance = CreateStyledGrid();
        dgvAttendance.Columns.Add("Code", "Mã NV");
        dgvAttendance.Columns.Add("Name", "Nhân Viên");
        dgvAttendance.Columns.Add("Shift", "Ca Trực");
        dgvAttendance.Columns.Add("CheckIn", "Giờ Check-in");
        dgvAttendance.Columns.Add("CheckOut", "Giờ Check-out");
        dgvAttendance.Columns.Add("WorkingHours", "Giờ Làm");
        dgvAttendance.Columns.Add("Late", "Đi Trễ (Phút)");
        dgvAttendance.Columns.Add("Status", "Trạng Thái");
        AddGridWithEmptyState(tabAttendance, dgvAttendance, "Chưa có bản ghi chấm công. Nhân viên cần check-in để tạo dữ liệu.");

        tabControl.TabPages.Add(tabLiveWorkstations);
        tabControl.TabPages.Add(tabEmployees);
        tabControl.TabPages.Add(tabShifts);
        tabControl.TabPages.Add(tabAttendance);

        this.Controls.Add(tabControl);
        this.Controls.Add(pnlHeader);
    }

    private DataGridView CreateStyledGrid()
    {
        var grid = new DataGridView();
        AppTheme.ApplyGridStyle(grid);
        grid.ColumnHeadersDefaultCellStyle.WrapMode = DataGridViewTriState.True;
        grid.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.AutoSize;
        grid.DefaultCellStyle.WrapMode = DataGridViewTriState.True;
        grid.AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.DisplayedCellsExceptHeaders;
        return grid;
    }

    private void AddGridWithEmptyState(TabPage tab, DataGridView grid, string message)
    {
        var emptyState = new Label
        {
            Dock = DockStyle.Fill,
            Text = message,
            TextAlign = ContentAlignment.MiddleCenter,
            Font = AppTheme.FontBody,
            ForeColor = AppTheme.TextSecondary,
            BackColor = Color.White,
            Visible = true
        };
        tab.Controls.Add(grid);
        tab.Controls.Add(emptyState);
        emptyState.BringToFront();
        _emptyStates[grid] = emptyState;
    }

    private async Task LoadSampleData()
    {
        using var client = new HttpClient { Timeout = TimeSpan.FromSeconds(15) };
        lblLoadStatus.Text = "Đang tải dữ liệu…";
        lblLoadStatus.ForeColor = AppTheme.TextSecondary;
        try
        {
            dgvEmployees.Rows.Clear();
            dgvShifts.Rows.Clear();
            dgvAttendance.Rows.Clear();
            dgvLiveWorkstations.Rows.Clear();
            foreach (var state in _emptyStates.Values)
            {
                state.Text = "Đang tải dữ liệu…";
                state.Visible = true;
                state.BringToFront();
            }

            // 1. Tải danh sách nhân viên, ca trực và chấm công
            var response = await client.GetAsync($"{AppTheme.ApiBaseUrl}/api/employees");
            if (response.IsSuccessStatusCode)
            {
                var content = await response.Content.ReadAsStringAsync();
                using var doc = JsonDocument.Parse(content);
                var root = doc.RootElement;
                if (root.TryGetProperty("data", out var data))
                {
                    if (data.TryGetProperty("employees", out var empArray) && empArray.ValueKind == JsonValueKind.Array)
                    {
                        foreach (var emp in empArray.EnumerateArray())
                        {
                            dgvEmployees.Rows.Add(
                                emp.GetProperty("employeeCode").GetString() ?? "",
                                emp.GetProperty("fullName").GetString() ?? "",
                                emp.GetProperty("phone").GetString() ?? "",
                                emp.GetProperty("role").GetString() ?? "",
                                emp.GetProperty("shiftName").GetString() ?? "",
                                emp.GetProperty("department").GetString() ?? "",
                                "🟢 " + (emp.GetProperty("status").GetString() ?? "Active")
                            );
                        }
                    }

                    if (data.TryGetProperty("shifts", out var shiftArray) && shiftArray.ValueKind == JsonValueKind.Array)
                    {
                        foreach (var s in shiftArray.EnumerateArray())
                        {
                            dgvShifts.Rows.Add(
                                s.GetProperty("code").GetString() ?? "",
                                s.GetProperty("name").GetString() ?? "",
                                s.GetProperty("startTime").GetString() ?? "",
                                s.GetProperty("endTime").GetString() ?? "",
                                s.GetProperty("breakMinute").GetInt32() + " phút",
                                s.GetProperty("status").GetString() ?? "Active"
                            );
                        }
                    }

                    if (data.TryGetProperty("attendances", out var attArray) && attArray.ValueKind == JsonValueKind.Array)
                    {
                        foreach (var att in attArray.EnumerateArray())
                        {
                            dgvAttendance.Rows.Add(
                                att.GetProperty("employeeCode").GetString() ?? "",
                                att.GetProperty("fullName").GetString() ?? "",
                                att.GetProperty("shiftName").GetString() ?? "",
                                att.GetProperty("checkIn").GetString() ?? "",
                                att.GetProperty("checkOut").GetString() ?? "",
                                att.GetProperty("workingHours").GetString() ?? "",
                                att.GetProperty("lateMinute").GetInt32() + " phút",
                                att.GetProperty("status").GetString() ?? "🟢 Đúng Giờ"
                            );
                        }
                    }
                }
            }
            else
            {
                throw new HttpRequestException($"API nhân viên trả {(int)response.StatusCode} ({response.ReasonPhrase}).");
            }

            // 2. Tải danh sách trạm POS & Nhân viên Online Realtime
            var wsRes = await client.GetAsync($"{AppTheme.ApiBaseUrl}/api/v1/shifts/sessions/online-workstations?branchId={CurrentSession.BranchId}");
            if (wsRes.IsSuccessStatusCode)
            {
                var wsJson = await wsRes.Content.ReadAsStringAsync();
                using var wsDoc = JsonDocument.Parse(wsJson);
                if (wsDoc.RootElement.TryGetProperty("data", out var wsArray) && wsArray.ValueKind == JsonValueKind.Array)
                {
                    foreach (var ws in wsArray.EnumerateArray())
                    {
                        bool isOnline = ws.GetProperty("isOnline").GetBoolean();
                        string status = isOnline ? "🟢 ĐANG BÁN HÀNG" : "⚪ OFFLINE";
                        string name = ws.GetProperty("fullName").GetString() ?? "";
                        string role = ws.GetProperty("role").GetString() ?? "";
                        string machine = ws.GetProperty("workstationName").GetString() ?? "N/A";
                        string ip = ws.TryGetProperty("ipAddress", out var ipP) && ipP.ValueKind == JsonValueKind.String ? ipP.GetString() ?? "127.0.0.1" : "127.0.0.1";
                        string loginTime = ws.TryGetProperty("lastLoginAt", out var llP) && llP.ValueKind == JsonValueKind.String 
                            ? (DateTime.TryParse(llP.GetString(), out var dt) ? dt.ToLocalTime().ToString("HH:mm:ss dd/MM") : "--:--") 
                            : "--:--";
                        string shiftName = ws.TryGetProperty("activeShiftName", out var sNP) && sNP.ValueKind == JsonValueKind.String ? sNP.GetString() ?? "Chưa mở ca" : "Chưa mở ca";
                        int ordCount = ws.GetProperty("currentSessionOrdersCount").GetInt32();
                        decimal rev = ws.GetProperty("currentSessionRevenue").GetDecimal();

                        dgvLiveWorkstations.Rows.Add(
                            status,
                            name,
                            role,
                            machine,
                            ip,
                            loginTime,
                            shiftName,
                            $"{ordCount} hóa đơn",
                            $"{rev:N0} VNĐ"
                        );
                    }
                }
            }

            SetEmptyState(dgvEmployees, "Chưa có nhân viên. Bấm ‘Cấp tài khoản’ để thêm.");
            SetEmptyState(dgvShifts, "Chưa có ca trực trong hệ thống.");
            SetEmptyState(dgvAttendance, "Chưa có bản ghi chấm công. Nhân viên cần check-in để tạo dữ liệu.");
            SetEmptyState(dgvLiveWorkstations, "Chưa có trạm POS hoặc nhân viên đang trực tuyến.");
            lblLoadStatus.Text = $"Đã tải: {dgvEmployees.Rows.Count} nhân viên · {dgvAttendance.Rows.Count} lượt chấm công";
        }
        catch (Exception ex)
        {
            foreach (var (grid, state) in _emptyStates)
            {
                state.Text = "Không tải được dữ liệu. Kiểm tra Backend rồi bấm Làm Mới.";
                state.Visible = grid.Rows.Count == 0;
            }
            lblLoadStatus.Text = "Lỗi tải dữ liệu";
            lblLoadStatus.ForeColor = Color.Firebrick;
        }
    }

    private void SetEmptyState(DataGridView grid, string message)
    {
        if (!_emptyStates.TryGetValue(grid, out var state)) return;
        state.Text = grid.Rows.Count == 0 ? message : string.Empty;
        state.Visible = grid.Rows.Count == 0;
        if (state.Visible) state.BringToFront();
    }
}
