using System;
using System.Collections.Generic;
using System.Drawing;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows.Forms;
using FontAwesome.Sharp;

namespace Desktop.Views;

public class ImportGoodsView : UserControl
{
    private Panel pnlHeader = null!;
    private Panel pnlOrderInfo = null!;
    private TextBox txtScanBarcode = null!;
    private NumericUpDown numScanQty = null!;
    private Button btnScan = null!;
    private Button btnRemoveRow = null!;
    private DataGridView dgvImported = null!;
    private Label lblOrderTag = null!;
    private Label lblMissingCount = null!;
    private Label lblExtraCount = null!;
    private Label lblWrongBarcodeCount = null!;
    private Label lblProgressStatus = null!;
    private Button btnConfirmStockIn = null!;

    private readonly HttpClient _httpClient = new();
    private readonly string _apiBaseUrl = AppTheme.ApiBaseUrl;

    public ImportGoodsView()
    {
        InitializeComponent();
        LoadOrderSample();
    }

    private void InitializeComponent()
    {
        this.Dock = DockStyle.Fill;
        this.BackColor = AppTheme.BackgroundGray;
        this.Padding = new Padding(24);

        // --- 1. Page Header ---
        pnlHeader = new Panel
        {
            Dock = DockStyle.Top,
            Height = 55,
            BackColor = Color.Transparent
        };

        var lblTitle = new Label
        {
            Text = "🚚 Nghiệp Vụ Nhập Hàng & Quét Mã Đối Soát (Goods Receiving)",
            Font = AppTheme.FontH1,
            ForeColor = AppTheme.TextPrimary,
            Location = new Point(0, 4),
            AutoSize = true
        };

        var lblSub = new Label
        {
            Text = "Quét kiểm đếm từng kiện hàng từ nhà cung cấp, phân loại Thiếu / Dư / Sai Barcode trước khi tăng kho",
            Font = AppTheme.FontCaption,
            ForeColor = AppTheme.TextSecondary,
            Location = new Point(2, 34),
            AutoSize = true
        };

        pnlHeader.Controls.Add(lblTitle);
        pnlHeader.Controls.Add(lblSub);

        // --- 2. Order Header Information Card (Vinamilk - #PN23001) ---
        pnlOrderInfo = new Panel
        {
            Dock = DockStyle.Top,
            Height = 85,
            BackColor = AppTheme.SurfaceWhite,
            Padding = new Padding(16, 12, 16, 12),
            Margin = new Padding(0, 8, 0, 8)
        };
        AppTheme.ApplyCardPanel(pnlOrderInfo);

        lblOrderTag = new Label
        {
            Text = "CHƯA CÓ ĐƠN NHẬP CẦN ĐỐI SOÁT",
            Font = AppTheme.FontBodyBold,
            ForeColor = AppTheme.TextSecondary,
            Location = new Point(16, 12),
            AutoSize = true
        };

        lblProgressStatus = new Label
        {
            Text = "📦 Hiện chưa có đơn hàng nhập mới nào cần đối soát hôm nay.",
            Font = new Font("Segoe UI", 10.5f, FontStyle.Regular),
            ForeColor = AppTheme.TextSecondary,
            Location = new Point(16, 44),
            AutoSize = true
        };

        var pnlOrderRight = new FlowLayoutPanel
        {
            Dock = DockStyle.Right,
            AutoSize = true,
            FlowDirection = FlowDirection.RightToLeft,
            BackColor = Color.Transparent,
            Padding = new Padding(0, 14, 0, 0)
        };

        btnConfirmStockIn = new Button
        {
            Text = "✅ Xác Nhận Nhập Kho",
            Size = new Size(200, 36),
            AutoSize = true,
            MinimumSize = new Size(190, 36)
        };
        AppTheme.ApplyPrimaryButton(btnConfirmStockIn);
        btnConfirmStockIn.Padding = new Padding(10, 2, 10, 2);
        btnConfirmStockIn.Click += async (s, e) => await ConfirmStockInAsync();
        pnlOrderRight.Controls.Add(btnConfirmStockIn);

        pnlOrderInfo.Controls.Add(lblOrderTag);
        pnlOrderInfo.Controls.Add(lblProgressStatus);
        pnlOrderInfo.Controls.Add(pnlOrderRight);

        // --- 3. Barcode Scanner Toolbar Card ---
        var pnlScanCard = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            MinimumSize = new Size(0, 65),
            BackColor = AppTheme.SurfaceWhite,
            Padding = new Padding(16, 14, 16, 12),
            Margin = new Padding(0, 8, 0, 8),
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = true
        };
        AppTheme.ApplyCardPanel(pnlScanCard);

        var lblScanPrompt = new Label
        {
            Text = "📷 Scan Barcode Kiện Hàng:",
            Font = AppTheme.FontBodyBold,
            ForeColor = AppTheme.TextPrimary,
            AutoSize = true,
            Margin = new Padding(0, 6, 12, 0)
        };

        txtScanBarcode = new TextBox
        {
            Size = new Size(260, 32),
            Font = new Font("Segoe UI", 11.5f, FontStyle.Bold),
            PlaceholderText = "Quét / nhập mã vạch (Enter)...",
            Margin = new Padding(0, 2, 12, 4)
        };
        txtScanBarcode.KeyDown += (s, e) =>
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                ProcessScanItem();
            }
        };

        var lblQtyPrompt = new Label
        {
            Text = "SL nhập:",
            Font = AppTheme.FontBodyBold,
            ForeColor = AppTheme.TextPrimary,
            AutoSize = true,
            Margin = new Padding(0, 7, 6, 0)
        };

        numScanQty = new NumericUpDown
        {
            Size = new Size(80, 32),
            Font = new Font("Segoe UI", 11f, FontStyle.Bold),
            Minimum = 1,
            Maximum = 99999,
            Value = 1,
            Margin = new Padding(0, 2, 12, 4)
        };

        btnScan = new Button
        {
            Text = "🔍 Quét / Thêm",
            Size = new Size(135, 34),
            AutoSize = true,
            MinimumSize = new Size(125, 34),
            Margin = new Padding(0, 2, 8, 4)
        };
        AppTheme.ApplyPrimaryButton(btnScan);
        btnScan.Padding = new Padding(8, 2, 8, 2);
        btnScan.Click += (s, e) => ProcessScanItem();

        btnRemoveRow = new Button
        {
            Text = "🗑 Xóa dòng",
            Size = new Size(110, 34),
            AutoSize = true,
            MinimumSize = new Size(100, 34),
            Margin = new Padding(0, 2, 0, 4)
        };
        AppTheme.ApplyOutlineButton(btnRemoveRow);
        btnRemoveRow.Padding = new Padding(8, 2, 8, 2);
        btnRemoveRow.Click += (s, e) =>
        {
            if (dgvImported.SelectedRows.Count > 0)
            {
                dgvImported.Rows.RemoveAt(dgvImported.SelectedRows[0].Index);
                UpdateOrderSummary();
            }
        };

        pnlScanCard.Controls.Add(lblScanPrompt);
        pnlScanCard.Controls.Add(txtScanBarcode);
        pnlScanCard.Controls.Add(lblQtyPrompt);
        pnlScanCard.Controls.Add(numScanQty);
        pnlScanCard.Controls.Add(btnScan);
        pnlScanCard.Controls.Add(btnRemoveRow);

        // --- 4. Discrepancy Status Pills (Thiếu 5, Dư 2, Sai barcode 1) ---
        var pnlDiscrepancy = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 44,
            BackColor = Color.Transparent,
            Padding = new Padding(0, 6, 0, 6)
        };

        lblMissingCount = CreatePillLabel("⚠️ Thiếu: 0 SP", AppTheme.DangerSubtle, AppTheme.Danger);
        lblExtraCount = CreatePillLabel("➕ Dư: 0 SP", AppTheme.WarningSubtle, AppTheme.Warning);
        lblWrongBarcodeCount = CreatePillLabel("❌ Sai Barcode: 0 SP", Color.FromArgb(245, 235, 255), Color.FromArgb(120, 40, 200));

        pnlDiscrepancy.Controls.Add(lblMissingCount);
        pnlDiscrepancy.Controls.Add(lblExtraCount);
        pnlDiscrepancy.Controls.Add(lblWrongBarcodeCount);

        // --- 5. Checked Goods DataGrid ---
        var pnlGrid = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = AppTheme.SurfaceWhite,
            Padding = new Padding(1),
            Margin = new Padding(0, 6, 0, 0)
        };
        AppTheme.ApplyCardPanel(pnlGrid);

        dgvImported = new DataGridView();
        AppTheme.ApplyGridStyle(dgvImported);
        dgvImported.ReadOnly = false;
        dgvImported.SelectionMode = DataGridViewSelectionMode.FullRowSelect;

        var colStatus = new DataGridViewTextBoxColumn { Name = "StatusIcon", HeaderText = "Đối Soát", ReadOnly = true, Width = 100 };
        var colBarcode = new DataGridViewTextBoxColumn { Name = "Barcode", HeaderText = "Mã Barcode", ReadOnly = true, Width = 135 };
        var colName = new DataGridViewTextBoxColumn { Name = "ProductName", HeaderText = "Tên Sản Phẩm", ReadOnly = true, AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill };
        var colExpected = new DataGridViewTextBoxColumn { Name = "ExpectedQty", HeaderText = "SL Giao Dự Kiến", ReadOnly = false, Width = 120 };
        var colActual = new DataGridViewTextBoxColumn { Name = "ActualQty", HeaderText = "SL Thực Nhận (sửa được)", ReadOnly = false, Width = 160 };
        var colDiff = new DataGridViewTextBoxColumn { Name = "Diff", HeaderText = "Chênh Lệch", ReadOnly = true, Width = 100 };
        var colNote = new DataGridViewTextBoxColumn { Name = "Note", HeaderText = "Ghi Chú Nghiệp Vụ", ReadOnly = false, Width = 170 };

        dgvImported.Columns.AddRange(colStatus, colBarcode, colName, colExpected, colActual, colDiff, colNote);
        dgvImported.CellEndEdit += (s, e) =>
        {
            if (e.RowIndex >= 0) RecalculateRow(dgvImported.Rows[e.RowIndex]);
        };

        pnlGrid.Controls.Add(dgvImported);

        this.Controls.Add(pnlGrid);
        this.Controls.Add(pnlDiscrepancy);
        this.Controls.Add(pnlScanCard);
        this.Controls.Add(pnlOrderInfo);
        this.Controls.Add(pnlHeader);
    }

    private Label CreatePillLabel(string text, Color bg, Color fg)
    {
        var lbl = new Label
        {
            Text = text,
            Font = AppTheme.FontBodyBold,
            BackColor = bg,
            ForeColor = fg,
            Padding = new Padding(12, 6, 12, 6),
            Margin = new Padding(0, 0, 15, 0),
            AutoSize = true
        };
        return lbl;
    }

    private void LoadOrderSample()
    {
        dgvImported.Rows.Clear();
        lblOrderTag.Text = "CHƯA CÓ ĐƠN NHẬP CẦN ĐỐI SOÁT";
        lblProgressStatus.Text = "📦 Hiện chưa có đơn hàng nhập mới nào cần đối soát hôm nay.";
        lblMissingCount.Text = "⚠️ Thiếu: 0 SP";
        lblExtraCount.Text = "➕ Dư: 0 SP";
        lblWrongBarcodeCount.Text = "❌ Sai Barcode: 0 SP";
    }

    private async Task EnsureAuthHeaderAsync()
    {
        if (string.IsNullOrWhiteSpace(CurrentSession.Token))
        {
            var auth = await LoginForm.TryAuthenticateWithBackendAsync("admin", "AdminPassword123!");
            CurrentSession.Token = auth?.Token ?? string.Empty;
        }
        if (!string.IsNullOrWhiteSpace(CurrentSession.Token))
        {
            _httpClient.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", CurrentSession.Token);
        }
    }

    private void AddOrMergeRow(int productId, string barcode, string name, int addQty, string note = "Hàng đạt chuẩn")
    {
        foreach (DataGridViewRow existing in dgvImported.Rows)
        {
            if (string.Equals(existing.Cells["Barcode"].Value?.ToString(), barcode, StringComparison.OrdinalIgnoreCase))
            {
                int.TryParse(existing.Cells["ExpectedQty"].Value?.ToString(), out int curExp);
                int.TryParse(existing.Cells["ActualQty"].Value?.ToString(), out int curAct);
                existing.Cells["ExpectedQty"].Value = curExp + addQty;
                existing.Cells["ActualQty"].Value = curAct + addQty;
                if (existing.Tag == null && productId > 0) existing.Tag = productId;
                RecalculateRow(existing);
                AntdUI.Message.success(this.FindForm() ?? new Form(), $"Đã cộng dồn +{addQty} cho '{name}' (Tổng nhận: {curAct + addQty})");
                return;
            }
        }

        int rowIdx = dgvImported.Rows.Add("✅ Khớp", barcode, name, addQty, addQty, 0, note);
        dgvImported.Rows[rowIdx].Tag = productId;
        UpdateOrderSummary();
        AntdUI.Message.success(this.FindForm() ?? new Form(), $"Đã thêm '{name}' (SL: {addQty}) vào biên bản nhập kho");
    }

    private void RecalculateRow(DataGridViewRow row)
    {
        int.TryParse(row.Cells["ExpectedQty"].Value?.ToString(), out int exp);
        int.TryParse(row.Cells["ActualQty"].Value?.ToString(), out int act);
        if (exp < 0) exp = 0;
        if (act < 0) act = 0;
        row.Cells["ExpectedQty"].Value = exp;
        row.Cells["ActualQty"].Value = act;

        int diff = act - exp;
        row.Cells["Diff"].Value = diff > 0 ? $"+{diff}" : diff.ToString();
        if (diff == 0)
        {
            row.Cells["StatusIcon"].Value = "✅ Khớp";
            row.Cells["Diff"].Style.ForeColor = AppTheme.Success;
        }
        else if (diff < 0)
        {
            row.Cells["StatusIcon"].Value = "⚠️ Thiếu";
            row.Cells["Diff"].Style.ForeColor = AppTheme.Danger;
        }
        else
        {
            row.Cells["StatusIcon"].Value = "➕ Dư";
            row.Cells["Diff"].Style.ForeColor = AppTheme.Warning;
        }

        UpdateOrderSummary();
    }

    private void UpdateOrderSummary()
    {
        int skuCount = dgvImported.Rows.Count;
        int totalQty = 0;
        int missing = 0;
        int extra = 0;

        foreach (DataGridViewRow row in dgvImported.Rows)
        {
            int.TryParse(row.Cells["ExpectedQty"].Value?.ToString(), out int exp);
            int.TryParse(row.Cells["ActualQty"].Value?.ToString(), out int act);
            totalQty += act;
            if (act < exp) missing++;
            else if (act > exp) extra++;
        }

        if (skuCount == 0)
        {
            lblOrderTag.Text = "CHƯA CÓ ĐƠN NHẬP CẦN ĐỐI SOÁT";
            lblProgressStatus.Text = "📦 Hiện chưa có đơn hàng nhập mới nào cần đối soát hôm nay.";
        }
        else
        {
            lblOrderTag.Text = $"ĐƠN NHẬP KHO THỰC TẾ   |   {skuCount} MẶT HÀNG   |   TỔNG SL NHẬN: {totalQty}";
            lblProgressStatus.Text = $"📦 Quét 1 lần định danh rồi nhập số lượng thực tế. Bấm 'Xác Nhận Nhập Kho' để cộng vào CSDL.";
        }

        lblMissingCount.Text = $"⚠️ Thiếu: {missing} SP";
        lblExtraCount.Text = $"➕ Dư: {extra} SP";
    }

    private async Task ConfirmStockInAsync()
    {
        if (dgvImported.Rows.Count == 0)
        {
            AntdUI.Message.info(this.FindForm() ?? new Form(), "Hiện tại chưa có kiện hàng nào được quét để xác nhận nhập kho.");
            return;
        }

        btnConfirmStockIn.Enabled = false;
        btnConfirmStockIn.Text = "⏳ Đang cập nhật kho...";

        try
        {
            await EnsureAuthHeaderAsync();
            int updatedCount = 0;
            int totalAdded = 0;
            var failedItems = new List<string>();

            foreach (DataGridViewRow row in dgvImported.Rows)
            {
                string barcode = row.Cells["Barcode"].Value?.ToString() ?? "";
                string name = row.Cells["ProductName"].Value?.ToString() ?? "";
                int.TryParse(row.Cells["ActualQty"].Value?.ToString(), out int actualQty);
                string note = row.Cells["Note"].Value?.ToString() ?? "Nhập kho thực tế";
                if (actualQty <= 0) continue;

                // Older local cache entries may contain a randomly assigned product ID.
                int productId = 0;
                if (!string.IsNullOrWhiteSpace(barcode))
                {
                    using var pRes = await _httpClient.GetAsync($"{_apiBaseUrl}/api/products/barcode/{Uri.EscapeDataString(barcode)}");
                    if (pRes.IsSuccessStatusCode)
                    {
                        var pJson = await pRes.Content.ReadAsStringAsync();
                        using var pDoc = JsonDocument.Parse(pJson);
                        if (pDoc.RootElement.TryGetProperty("data", out var data) && data.ValueKind == JsonValueKind.Object &&
                            data.TryGetProperty("barcode", out var code) && string.Equals(code.GetString(), barcode, StringComparison.OrdinalIgnoreCase) &&
                            data.TryGetProperty("productId", out var pidEl))
                        {
                            productId = pidEl.GetInt32();
                        }
                    }
                    else
                    {
                        failedItems.Add($"{name} ({barcode}) — tra cứu mã vạch thất bại (HTTP {(int)pRes.StatusCode}).");
                        continue;
                    }
                }

                if (productId <= 0)
                {
                    failedItems.Add($"{name} (không tìm thấy ProductId)");
                    continue;
                }

                var payload = new { quantityChange = actualQty, note = $"[Nhập kho] {note}" };
                using var content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json");
                using var resp = await _httpClient.PutAsync($"{_apiBaseUrl}/api/inventory/{productId}/adjust?branchId={CurrentSession.BranchId}", content);

                if (resp.IsSuccessStatusCode)
                {
                    updatedCount++;
                    totalAdded += actualQty;
                }
                else
                {
                    failedItems.Add($"{name} ({barcode}) — không thể cộng {actualQty} vào kho chi nhánh {CurrentSession.BranchId} (HTTP {(int)resp.StatusCode}).");
                }
            }

            if (failedItems.Count == 0 && updatedCount > 0)
            {
                MessageBox.Show(
                    "✅ ĐÃ XÁC NHẬN NHẬP KHO THÀNH CÔNG!\n\n" +
                    $"• Số mặt hàng đã cộng kho: {updatedCount}\n" +
                    $"• Tổng số lượng cộng thêm: +{totalAdded}\n" +
                    "• Tồn kho hệ thống đã cập nhật thật trên Backend. Bạn có thể qua tab 'Quản Lý Tồn Kho' để kiểm tra ngay.",
                    "Tăng tồn kho thành công", MessageBoxButtons.OK, MessageBoxIcon.Information);
                LoadOrderSample();
            }
            else if (updatedCount > 0)
            {
                MessageBox.Show(
                    $"Đã cập nhật {updatedCount} mặt hàng (+{totalAdded} SP).\nCác mặt hàng lỗi:\n- " + string.Join("\n- ", failedItems),
                    "Hoàn tất một phần", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            else
            {
                MessageBox.Show(
                    "Không thể cập nhật tồn kho:\n- " + string.Join("\n- ", failedItems),
                    "Lỗi nhập kho", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Lỗi kết nối máy chủ khi nhập kho:\n{ex.Message}", "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally
        {
            btnConfirmStockIn.Text = "✅ Xác Nhận Nhập Kho";
            btnConfirmStockIn.Enabled = true;
        }
    }

    private async void ProcessScanItem()
    {
        string code = txtScanBarcode.Text.Trim();
        if (string.IsNullOrEmpty(code)) return;
        int addQty = (int)numScanQty.Value;

        try
        {
            await EnsureAuthHeaderAsync();
            var res = await _httpClient.GetAsync($"{_apiBaseUrl}/api/products/barcode/{code}");
            if (res.IsSuccessStatusCode)
            {
                var content = await res.Content.ReadAsStringAsync();
                using var doc = JsonDocument.Parse(content);
                var root = doc.RootElement;
                int productId = 0;
                string name = "Sản phẩm";
                if (root.TryGetProperty("data", out var data))
                {
                    if (data.TryGetProperty("productId", out var pidEl)) productId = pidEl.GetInt32();
                    if (data.TryGetProperty("productName", out var pName)) name = pName.GetString() ?? "Sản phẩm";
                }

                AddOrMergeRow(productId, code, name, addQty);
                txtScanBarcode.Clear();
                numScanQty.Value = 1;
                txtScanBarcode.Focus();
                return;
            }
        }
        catch { }

        // Fallback to local cache if Backend lookup fails
        var dsProd = DataStore.FindProductByBarcode(code);
        if (dsProd != null)
        {
            AddOrMergeRow(dsProd.ProductId, code, dsProd.ProductName, addQty);
            txtScanBarcode.Clear();
            numScanQty.Value = 1;
            txtScanBarcode.Focus();
            return;
        }

        var confirm = MessageBox.Show(
            $"Mã vạch kiện hàng '{code}' chưa có trong hệ thống dữ liệu siêu thị!\n\nBạn có muốn mở popup thêm mới sản phẩm ngay bây giờ không?",
            "Mã hàng mới",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Question);

        if (confirm == DialogResult.Yes)
        {
            using var addForm = new AddProductForm(_httpClient, _apiBaseUrl, code);
            if (addForm.ShowDialog(this.FindForm()) == DialogResult.OK && addForm.CreatedProduct != null)
            {
                var newProd = addForm.CreatedProduct;
                AddOrMergeRow(newProd.ProductId, newProd.Barcode, newProd.ProductName, addQty, $"Mới tạo từ NCC (Mã: {newProd.Barcode})");
            }
        }

        txtScanBarcode.Clear();
        numScanQty.Value = 1;
        txtScanBarcode.Focus();
    }
}
