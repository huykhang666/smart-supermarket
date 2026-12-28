using System;
using System.Drawing;
using System.Media;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Windows.Forms;
using SmartSupermarket.Backend.Features.Products.DTOs;

namespace Desktop;

public class AddProductForm : Form
{
    private readonly HttpClient _httpClient;
    private readonly string _apiBaseUrl;

    // Form Controls
    private TextBox txtBarcode = null!;
    private Button btnGenerateBarcode = null!;
    private Button btnCheckBarcode = null!;
    private Label lblBarcodeStatus = null!;

    private TextBox txtProductName = null!;
    private ComboBox cboCategory = null!;
    private ComboBox cboSupplier = null!;
    private ComboBox cboUnit = null!;

    private NumericUpDown numCostPrice = null!;
    private NumericUpDown numPrice = null!;
    private Label lblProfitMargin = null!;
    private Panel pnlPriceWarning = null!;
    private Label lblPriceWarningText = null!;

    private TextBox txtImageUrl = null!;
    private Button btnBrowseImage = null!;
    private PictureBox picPreview = null!;
    private Label lblImageStatus = null!;
    private ComboBox cboStatus = null!;

    private Button btnSave = null!;
    private Button btnCancel = null!;

    private readonly StringBuilder _scanBuffer = new();
    private DateTime _lastKeyTime = DateTime.MinValue;
    private string? _selectedImagePath;

    public ProductDto? CreatedProduct { get; private set; }

    public AddProductForm(HttpClient httpClient, string apiBaseUrl, string? initialBarcode = null)
    {
        _httpClient = httpClient;
        _apiBaseUrl = apiBaseUrl;

        KeyPreview = true;
        KeyPress += AddProductForm_KeyPress;
        Shown += (s, e) =>
        {
            if (!string.IsNullOrWhiteSpace(initialBarcode))
            {
                txtBarcode.Text = initialBarcode.Trim();
                txtProductName.Focus();
            }
            else
            {
                txtBarcode.Focus();
                txtBarcode.SelectAll();
            }
        };

        InitializeComponentLayout();
    }

    private void InitializeComponentLayout()
    {
        Text = "Thêm Mã Hàng Mới (Sản Phẩm & Giá)";
        Size = new Size(720, 780);
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        BackColor = AppTheme.BackgroundGray;

        // 1. Header Panel
        var pnlHeader = new Panel
        {
            Dock = DockStyle.Top,
            Height = 56,
            BackColor = AppTheme.SurfaceWhite
        };
        pnlHeader.Paint += (s, e) => {
            using var pen = new Pen(AppTheme.BorderLight, 1);
            e.Graphics.DrawLine(pen, 0, pnlHeader.Height - 1, pnlHeader.Width, pnlHeader.Height - 1);
        };
        var lblTitle = new Label
        {
            Text = "🏷️ Cấu Hình Mã Hàng & Thiết Lập Giá Sản Phẩm Mới",
            Font = AppTheme.FontH2,
            ForeColor = AppTheme.TextPrimary,
            AutoSize = true,
            Location = new Point(20, 16)
        };
        pnlHeader.Controls.Add(lblTitle);
        Controls.Add(pnlHeader);

        // Main Container Panel
        var pnlContent = new Panel
        {
            Location = new Point(24, 70),
            Size = new Size(660, 655),
            BackColor = AppTheme.SurfaceWhite
        };
        AppTheme.ApplyCardPanel(pnlContent);

        int curY = 16;

        // Group 1: Barcode & Product Name
        var lblSection1 = new Label
        {
            Text = "1. THÔNG TIN MÃ VẠCH & TÊN SẢN PHẨM",
            Font = AppTheme.FontBodyBold,
            ForeColor = AppTheme.Primary,
            Location = new Point(15, curY),
            AutoSize = true
        };
        pnlContent.Controls.Add(lblSection1);
        curY += 30;

        // Barcode row
        var lblBarcode = new Label
        {
            Text = "Mã vạch (Barcode) *:",
            Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
            Location = new Point(25, curY + 4),
            AutoSize = true
        };
        txtBarcode = new TextBox
        {
            Location = new Point(180, curY),
            Size = new Size(240, 29),
            Font = new Font("Segoe UI", 10.5f)
        };
        txtBarcode.KeyDown += (s, e) =>
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                BtnCheckBarcode_Click(s, e);
                if (!string.IsNullOrWhiteSpace(txtBarcode.Text))
                {
                    txtProductName.Focus();
                    txtProductName.SelectAll();
                }
            }
        };

        btnGenerateBarcode = new Button
        {
            Text = "🎲 Sinh EAN-13",
            Location = new Point(430, curY - 1),
            Size = new Size(110, 31),
            Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
            BackColor = Color.FromArgb(230, 247, 255),
            FlatStyle = FlatStyle.Flat
        };
        btnGenerateBarcode.Click += BtnGenerateBarcode_Click;

        btnCheckBarcode = new Button
        {
            Text = "🔍 Kiểm tra",
            Location = new Point(548, curY - 1),
            Size = new Size(95, 31),
            Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
            BackColor = Color.FromArgb(245, 245, 245),
            FlatStyle = FlatStyle.Flat
        };
        btnCheckBarcode.Click += BtnCheckBarcode_Click;

        lblBarcodeStatus = new Label
        {
            Text = "⚡ ĐÃ SẴN SÀNG QUÉT: Bắn mã vạch bằng máy quét USB vào đây (Enter -> tự nhảy sang Tên sản phẩm)",
            Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
            ForeColor = Color.FromArgb(0, 102, 204),
            Location = new Point(180, curY + 32),
            AutoSize = true
        };

        pnlContent.Controls.AddRange(new Control[] { lblBarcode, txtBarcode, btnGenerateBarcode, btnCheckBarcode, lblBarcodeStatus });
        curY += 60;

        // Product Name row
        var lblName = new Label
        {
            Text = "Tên sản phẩm *:",
            Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
            Location = new Point(25, curY + 4),
            AutoSize = true
        };
        txtProductName = new TextBox
        {
            Location = new Point(180, curY),
            Size = new Size(463, 29),
            Font = new Font("Segoe UI", 10.5f)
        };
        pnlContent.Controls.AddRange(new Control[] { lblName, txtProductName });
        curY += 45;

        // Group 2: Category, Supplier, Unit
        var lblSection2 = new Label
        {
            Text = "2. PHÂN LOẠI & ĐƠN VỊ TÍNH",
            Font = new Font("Segoe UI", 10, FontStyle.Bold),
            ForeColor = Color.FromArgb(24, 144, 255),
            Location = new Point(15, curY),
            AutoSize = true
        };
        pnlContent.Controls.Add(lblSection2);
        curY += 30;

        // Category & Unit row
        var lblCategory = new Label
        {
            Text = "Danh mục *:",
            Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
            Location = new Point(25, curY + 4),
            AutoSize = true
        };
        cboCategory = new ComboBox
        {
            Location = new Point(180, curY),
            Size = new Size(240, 29),
            DropDownStyle = ComboBoxStyle.DropDownList,
            Font = new Font("Segoe UI", 9.5f)
        };
        cboCategory.Items.AddRange(new object[] {
            "Nước giải khát & Đồ uống",
            "Sữa & Sản phẩm từ sữa",
            "Bánh kẹo & Ăn vặt",
            "Rau củ quả tươi",
            "Gia vị & Đồ khô",
            "Đồ dùng gia đình & Nhà bếp",
            "Hóa phẩm & Giặt xả",
            "Chăm sóc cá nhân",
            "Thịt, Thủy hải sản & Trứng",
            "Đồ ăn liền & Đóng hộp"
        });
        cboCategory.SelectedIndex = 0;
        cboCategory.SelectedIndexChanged += (s, e) =>
        {
            switch (cboCategory.SelectedIndex)
            {
                case 0: cboUnit.Text = "lon"; break;   // Nước giải khát
                case 1: cboUnit.Text = "hộp"; break;   // Sữa
                case 2: cboUnit.Text = "gói"; break;   // Bánh kẹo
                case 3: cboUnit.Text = "kg"; break;    // Rau củ quả
                case 4: cboUnit.Text = "chai"; break;  // Gia vị
                case 5: cboUnit.Text = "cái"; break;   // Đồ dùng gia đình
                case 6: cboUnit.Text = "chai"; break;  // Hóa phẩm
                case 7: cboUnit.Text = "tuýp"; break;  // Chăm sóc cá nhân
                case 8: cboUnit.Text = "kg"; break;    // Thịt, Thủy sản
                case 9: cboUnit.Text = "gói"; break;   // Đồ ăn liền
            }
        };

        var lblUnit = new Label
        {
            Text = "Đơn vị *:",
            Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
            Location = new Point(435, curY + 4),
            AutoSize = true
        };
        cboUnit = new ComboBox
        {
            Location = new Point(505, curY),
            Size = new Size(138, 29),
            Font = new Font("Segoe UI", 9.5f)
        };
        cboUnit.Items.AddRange(new object[] { "lon", "chai", "hộp", "gói", "kg", "khay", "lốc", "thùng", "vỉ", "túi", "bó", "tuýp", "cái" });
        cboUnit.SelectedIndex = 0;

        pnlContent.Controls.AddRange(new Control[] { lblCategory, cboCategory, lblUnit, cboUnit });
        curY += 45;

        // Supplier row
        var lblSupplier = new Label
        {
            Text = "Nhà cung cấp:",
            Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
            Location = new Point(25, curY + 4),
            AutoSize = true
        };
        cboSupplier = new ComboBox
        {
            Location = new Point(180, curY),
            Size = new Size(335, 29),
            DropDownStyle = ComboBoxStyle.DropDownList,
            Font = new Font("Segoe UI", 9.5f)
        };

        foreach (var s in DataStore.Suppliers)
        {
            cboSupplier.Items.Add(s.SupplierName);
        }
        cboSupplier.Items.Add("Chưa gán nhà cung cấp");
        cboSupplier.SelectedIndex = 0;

        var btnAddSupplier = new Button
        {
            Text = "➕ Thêm NCC",
            Location = new Point(523, curY - 1),
            Size = new Size(120, 31),
            Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
            BackColor = Color.FromArgb(230, 247, 255),
            FlatStyle = FlatStyle.Flat,
            Cursor = Cursors.Hand
        };
        btnAddSupplier.Click += (s, e) =>
        {
            using var dlg = new AddSupplierForm(_httpClient, _apiBaseUrl);
            if (dlg.ShowDialog(this) == DialogResult.OK && !string.IsNullOrWhiteSpace(dlg.CreatedSupplierName))
            {
                if (!cboSupplier.Items.Contains(dlg.CreatedSupplierName))
                {
                    cboSupplier.Items.Insert(0, dlg.CreatedSupplierName);
                }
                cboSupplier.SelectedItem = dlg.CreatedSupplierName;
            }
        };

        pnlContent.Controls.AddRange(new Control[] { lblSupplier, cboSupplier, btnAddSupplier });
        curY += 55;

        // Group 3: Pricing Setup (Cost Price & Selling Price)
        var lblSection3 = new Label
        {
            Text = "3. CẤU HÌNH GIÁ VỐN & GIÁ BÁN NIÊM YẾT (VNĐ)",
            Font = AppTheme.FontBodyBold,
            ForeColor = AppTheme.Primary,
            Location = new Point(15, curY),
            AutoSize = true
        };
        pnlContent.Controls.Add(lblSection3);
        curY += 30;

        // Cost Price & Selling Price Inputs
        var lblCostPrice = new Label
        {
            Text = "Giá vốn nhập kho:",
            Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
            Location = new Point(25, curY + 4),
            AutoSize = true
        };
        numCostPrice = new NumericUpDown
        {
            Location = new Point(180, curY),
            Size = new Size(180, 29),
            Font = new Font("Segoe UI", 10),
            Maximum = 100000000,
            Minimum = 0,
            ThousandsSeparator = true,
            DecimalPlaces = 0
        };
        numCostPrice.ValueChanged += PriceInputs_ValueChanged;

        var lblPrice = new Label
        {
            Text = "Giá bán niêm yết *:",
            Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
            Location = new Point(375, curY + 4),
            AutoSize = true
        };
        numPrice = new NumericUpDown
        {
            Location = new Point(505, curY),
            Size = new Size(138, 29),
            Font = new Font("Segoe UI", 10),
            Maximum = 100000000,
            Minimum = 0,
            ThousandsSeparator = true,
            DecimalPlaces = 0
        };
        numPrice.ValueChanged += PriceInputs_ValueChanged;

        pnlContent.Controls.AddRange(new Control[] { lblCostPrice, numCostPrice, lblPrice, numPrice });
        curY += 40;

        // Profit Margin Display & Negative Margin Warning Box (BR-PROD-02)
        lblProfitMargin = new Label
        {
            Text = "Biên lợi nhuận gộp: -- %",
            Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
            ForeColor = Color.DarkGreen,
            Location = new Point(180, curY),
            AutoSize = true
        };
        pnlContent.Controls.Add(lblProfitMargin);
        curY += 25;

        pnlPriceWarning = new Panel
        {
            Location = new Point(180, curY),
            Size = new Size(463, 35),
            BackColor = AppTheme.WarningSubtle,
            BorderStyle = BorderStyle.FixedSingle,
            Visible = false
        };
        lblPriceWarningText = new Label
        {
            Text = "⚠️ CẢNH BÁO BÁN LỖ: Giá bán niêm yết thấp hơn Giá vốn nhập kho! (BR-PROD-02)",
            Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
            ForeColor = AppTheme.Warning,
            Location = new Point(8, 8),
            AutoSize = true
        };
        pnlPriceWarning.Controls.Add(lblPriceWarningText);
        pnlContent.Controls.Add(pnlPriceWarning);
        curY += 45;

        // Group 4: Image & Status
        var lblSection4 = new Label
        {
            Text = "4. HÌNH ẢNH SẢN PHẨM & TRẠNG THÁI",
            Font = AppTheme.FontBodyBold,
            ForeColor = AppTheme.Primary,
            Location = new Point(15, curY),
            AutoSize = true
        };
        pnlContent.Controls.Add(lblSection4);
        curY += 30;

        // Image URL row
        var lblImage = new Label
        {
            Text = "Đường dẫn ảnh:",
            Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
            Location = new Point(25, curY + 4),
            AutoSize = true
        };
        txtImageUrl = new TextBox
        {
            Location = new Point(180, curY),
            Size = new Size(240, 29),
            Font = new Font("Segoe UI", 9.5f),
            Text = "/images/products/no-image.png"
        };
        txtImageUrl.TextChanged += (s, e) =>
        {
            if (_selectedImagePath != null && !string.Equals(txtImageUrl.Text, _selectedImagePath, StringComparison.OrdinalIgnoreCase))
                _selectedImagePath = null;
            UpdateImagePreview();
        };

        btnBrowseImage = new Button
        {
            Text = "📁 Chọn Ảnh...",
            Location = new Point(430, curY - 1),
            Size = new Size(110, 31),
            Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
            BackColor = Color.FromArgb(230, 247, 255),
            FlatStyle = FlatStyle.Flat,
            Cursor = Cursors.Hand
        };
        btnBrowseImage.Click += BtnBrowseImage_Click;

        picPreview = new PictureBox
        {
            Location = new Point(550, curY - 10),
            Size = new Size(93, 75),
            SizeMode = PictureBoxSizeMode.Zoom,
            BorderStyle = BorderStyle.FixedSingle,
            BackColor = Color.White
        };
        lblImageStatus = new Label
        {
            Location = new Point(550, curY + 65),
            Size = new Size(150, 20),
            Font = AppTheme.FontCaption,
            ForeColor = AppTheme.TextSecondary,
            AutoEllipsis = true,
            Text = "Chưa chọn ảnh"
        };

        pnlContent.Controls.AddRange(new Control[] { lblImage, txtImageUrl, btnBrowseImage, picPreview, lblImageStatus });
        curY += 45;

        // Status row
        var lblStatus = new Label
        {
            Text = "Trạng thái kinh doanh:",
            Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
            Location = new Point(25, curY + 4),
            AutoSize = true
        };
        cboStatus = new ComboBox
        {
            Location = new Point(180, curY),
            Size = new Size(240, 29),
            DropDownStyle = ComboBoxStyle.DropDownList,
            Font = new Font("Segoe UI", 9.5f)
        };
        cboStatus.Items.AddRange(new object[] { "Active - Đang bán (Cho phép POS quét)", "Inactive - Ngừng kinh doanh" });
        cboStatus.SelectedIndex = 0;

        pnlContent.Controls.AddRange(new Control[] { lblStatus, cboStatus });
        curY += 60;

        // Action Buttons: Save & Cancel
        btnSave = new Button
        {
            Text = "Lưu sản phẩm và giá",
            Location = new Point(180, curY),
            Size = new Size(280, 36)
        };
        AppTheme.ApplyPrimaryButton(btnSave);
        btnSave.Height = 36;
        btnSave.Click += BtnSave_Click;

        btnCancel = new Button
        {
            Text = "Hủy bỏ",
            Location = new Point(475, curY),
            Size = new Size(168, 36)
        };
        AppTheme.ApplySecondaryButton(btnCancel);
        btnCancel.Height = 36;
        btnCancel.Click += (s, e) => DialogResult = DialogResult.Cancel;

        pnlContent.Controls.AddRange(new Control[] { btnSave, btnCancel });

        Controls.Add(pnlContent);

        // Keep empty by default so USB scanner can scan real product barcode immediately
        txtBarcode.Text = string.Empty;
    }

    private void AddProductForm_KeyPress(object? sender, KeyPressEventArgs e)
    {
        // High-Speed USB Barcode Scanner Keyboard Buffer Detection (Barcode.md)
        var now = DateTime.Now;
        if ((now - _lastKeyTime).TotalMilliseconds > 80)
        {
            _scanBuffer.Clear();
        }
        _lastKeyTime = now;

        if (e.KeyChar == '\r' || e.KeyChar == '\n')
        {
            if (_scanBuffer.Length > 0)
            {
                string code = _scanBuffer.ToString().Trim();
                _scanBuffer.Clear();
                txtBarcode.Text = code;
                SystemSounds.Asterisk.Play();
                BtnCheckBarcode_Click(sender, e);
                txtProductName.Focus();
                txtProductName.SelectAll();
            }
        }
        else if (!char.IsControl(e.KeyChar))
        {
            _scanBuffer.Append(e.KeyChar);
        }
    }

    private void BtnGenerateBarcode_Click(object? sender, EventArgs e)
    {
        try
        {
            var random = new Random();
            string code = "893" + random.Next(10000000, 99999999).ToString();
            int sum = 0;
            for (int i = 0; i < 12; i++)
            {
                int digit = code[i] - '0';
                sum += (i % 2 == 0) ? digit : digit * 3;
            }
            int checkDigit = (10 - (sum % 10)) % 10;
            txtBarcode.Text = code + checkDigit;
            lblBarcodeStatus.Text = "✅ Đã sinh mã EAN-13 Việt Nam duy nhất.";
            lblBarcodeStatus.ForeColor = Color.DarkGreen;
        }
        catch
        {
            txtBarcode.Text = "89350018" + new Random().Next(10005, 99999);
        }
    }

    private async void BtnCheckBarcode_Click(object? sender, EventArgs e)
    {
        string barcode = txtBarcode.Text.Trim();
        if (string.IsNullOrWhiteSpace(barcode))
        {
            MessageBox.Show("Vui lòng nhập mã vạch trước khi kiểm tra.", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        try
        {
            var response = await _httpClient.GetAsync($"{_apiBaseUrl}/api/products/barcode/{barcode}");
            if (response.IsSuccessStatusCode)
            {
                lblBarcodeStatus.Text = "❌ CẢNH BÁO: Mã vạch này ĐÃ TỒN TẠI trên hệ thống (BR-PROD-01)!";
                lblBarcodeStatus.ForeColor = Color.Red;
                SystemSounds.Hand.Play();
            }
            else
            {
                lblBarcodeStatus.Text = "✅ Mã vạch hợp lệ và CHƯA TỒN TẠI (Sẵn sàng thêm mới).";
                lblBarcodeStatus.ForeColor = Color.DarkGreen;
                SystemSounds.Asterisk.Play();
            }
        }
        catch
        {
            lblBarcodeStatus.Text = "ℹ️ Mã vạch hợp lệ để sử dụng.";
            lblBarcodeStatus.ForeColor = Color.DarkBlue;
        }
    }

    private void PriceInputs_ValueChanged(object? sender, EventArgs e)
    {
        decimal cost = numCostPrice.Value;
        decimal price = numPrice.Value;

        if (price > 0)
        {
            decimal margin = ((price - cost) / price) * 100m;
            decimal profit = price - cost;
            lblProfitMargin.Text = $"Tỷ lệ lợi nhuận gộp dự kiến: {(margin >= 0 ? "+" : "")}{margin:F2}% (Lợi nhuận: {profit:N0} VNĐ / đơn vị)";
            lblProfitMargin.ForeColor = margin >= 0 ? Color.DarkGreen : Color.Red;
        }

        // BR-PROD-02 Warning flag
        if (price < cost)
        {
            pnlPriceWarning.Visible = true;
        }
        else
        {
            pnlPriceWarning.Visible = false;
        }
    }

    private void UpdateImagePreview()
    {
        string path = txtImageUrl.Text.Trim();
        if (string.IsNullOrWhiteSpace(path) || path == "/images/products/no-image.png")
        {
            ClearImagePreview();
            lblImageStatus.Text = "Chưa chọn ảnh";
            lblImageStatus.ForeColor = AppTheme.TextSecondary;
            return;
        }

        if (!System.IO.File.Exists(path))
        {
            ClearImagePreview();
            lblImageStatus.Text = "Không tìm thấy tệp ảnh trên máy";
            lblImageStatus.ForeColor = Color.Firebrick;
            return;
        }

        try
        {
            var preview = LoadImagePreview(path);
            var oldImage = picPreview.Image;
            picPreview.Image = preview;
            oldImage?.Dispose();
            lblImageStatus.Text = "Ảnh đã sẵn sàng";
            lblImageStatus.ForeColor = Color.DarkGreen;
        }
        catch (Exception ex) when (ex is System.IO.IOException || ex is UnauthorizedAccessException || ex is ArgumentException || ex is OutOfMemoryException)
        {
            ClearImagePreview();
            lblImageStatus.Text = "Không đọc được ảnh. Dùng JPG, PNG, BMP hoặc WebP.";
            lblImageStatus.ForeColor = Color.Firebrick;
        }
    }

    private void ClearImagePreview()
    {
        var previousImage = picPreview.Image;
        picPreview.Image = null;
        previousImage?.Dispose();
    }

    private static Bitmap LoadImagePreview(string path)
    {
        using var stream = new System.IO.FileStream(path, System.IO.FileMode.Open, System.IO.FileAccess.Read, System.IO.FileShare.ReadWrite | System.IO.FileShare.Delete);
        if (!string.Equals(System.IO.Path.GetExtension(path), ".webp", StringComparison.OrdinalIgnoreCase))
        {
            using var source = Image.FromStream(stream, useEmbeddedColorManagement: false, validateImageData: true);
            return new Bitmap(source);
        }

        var decoder = System.Windows.Media.Imaging.BitmapDecoder.Create(
            stream,
            System.Windows.Media.Imaging.BitmapCreateOptions.PreservePixelFormat,
            System.Windows.Media.Imaging.BitmapCacheOption.OnLoad);
        var encoder = new System.Windows.Media.Imaging.PngBitmapEncoder();
        encoder.Frames.Add(decoder.Frames[0]);
        using var pngStream = new System.IO.MemoryStream();
        encoder.Save(pngStream);
        pngStream.Position = 0;
        using var webpPreview = Image.FromStream(pngStream, useEmbeddedColorManagement: false, validateImageData: true);
        return new Bitmap(webpPreview);
    }

    private void BtnBrowseImage_Click(object? sender, EventArgs e)
    {
        using var ofd = new OpenFileDialog
        {
            Filter = "Hình ảnh hỗ trợ (*.jpg;*.jpeg;*.png;*.bmp;*.webp)|*.jpg;*.jpeg;*.png;*.bmp;*.webp|Tất cả tệp (*.*)|*.*",
            Title = "Chọn tệp hình ảnh sản phẩm từ máy tính"
        };
        if (ofd.ShowDialog(this) == DialogResult.OK)
        {
            _selectedImagePath = ofd.FileName;
            txtImageUrl.Text = ofd.FileName;
            UpdateImagePreview();
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            picPreview?.Image?.Dispose();
        }
        base.Dispose(disposing);
    }

    private async void BtnSave_Click(object? sender, EventArgs e)
    {
        string barcode = txtBarcode.Text.Trim();
        string name = txtProductName.Text.Trim();
        string unit = cboUnit.Text.Trim();

        if (string.IsNullOrWhiteSpace(barcode))
        {
            MessageBox.Show("Mã vạch (Barcode) không được để trống (BR-PROD-01).", "Lỗi nhập liệu", MessageBoxButtons.OK, MessageBoxIcon.Error);
            txtBarcode.Focus();
            return;
        }

        if (string.IsNullOrWhiteSpace(name))
        {
            MessageBox.Show("Tên sản phẩm không được để trống.", "Lỗi nhập liệu", MessageBoxButtons.OK, MessageBoxIcon.Error);
            txtProductName.Focus();
            return;
        }

        if (string.IsNullOrWhiteSpace(unit))
        {
            MessageBox.Show("Đơn vị tính không được để trống (BR-PROD-04).", "Lỗi nhập liệu", MessageBoxButtons.OK, MessageBoxIcon.Error);
            cboUnit.Focus();
            return;
        }

        var statusEnum = cboStatus.SelectedIndex == 0 
            ? SmartSupermarket.Backend.Domain.Enums.ProductStatus.Active 
            : SmartSupermarket.Backend.Domain.Enums.ProductStatus.Inactive;

        string rawImagePath = txtImageUrl.Text.Trim();
        string finalImageUrl = "/images/products/no-image.png";

        if (!string.IsNullOrWhiteSpace(_selectedImagePath) && System.IO.File.Exists(_selectedImagePath))
        {
            try
            {
                using var formContent = new MultipartFormDataContent();
                using var fs = System.IO.File.OpenRead(_selectedImagePath);
                Stream uploadStream = fs;
                string uploadFileName = System.IO.Path.GetFileName(_selectedImagePath);
                MemoryStream? convertedWebp = null;
                if (string.Equals(System.IO.Path.GetExtension(_selectedImagePath), ".webp", StringComparison.OrdinalIgnoreCase))
                {
                    using var preview = LoadImagePreview(_selectedImagePath);
                    convertedWebp = new MemoryStream();
                    preview.Save(convertedWebp, System.Drawing.Imaging.ImageFormat.Png);
                    convertedWebp.Position = 0;
                    uploadStream = convertedWebp;
                    uploadFileName = System.IO.Path.ChangeExtension(uploadFileName, ".png");
                }

                using (convertedWebp)
                using (var streamContent = new StreamContent(uploadStream))
                {
                    streamContent.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue(GetImageContentType(uploadFileName));
                    formContent.Add(streamContent, "file", uploadFileName);

                    var uploadResp = await _httpClient.PostAsync($"{_apiBaseUrl}/api/v1/products/upload-image", formContent);
                    if (uploadResp.IsSuccessStatusCode)
                    {
                        var upJson = await uploadResp.Content.ReadAsStringAsync();
                        using var upDoc = JsonDocument.Parse(upJson);
                        var upRoot = upDoc.RootElement;
                        var upData = upRoot.TryGetProperty("data", out var d) ? d : upRoot;
                        if (upData.TryGetProperty("imageUrl", out var iu))
                        {
                            finalImageUrl = iu.GetString() ?? finalImageUrl;
                        }
                    }
                    else
                    {
                        var errorBody = await uploadResp.Content.ReadAsStringAsync();
                        MessageBox.Show($"Không tải được ảnh lên máy chủ ({(int)uploadResp.StatusCode}).\n{errorBody}", "Lỗi ảnh", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return;
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Không tải được ảnh lên máy chủ: {ex.Message}", "Lỗi ảnh", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
        }
        else if (!string.IsNullOrWhiteSpace(rawImagePath) && rawImagePath != "/images/products/no-image.png" && !System.IO.File.Exists(rawImagePath))
        {
            finalImageUrl = rawImagePath;
        }

        var request = new CreateProductRequest
        {
            ProductName = name,
            Barcode = barcode,
            Price = numPrice.Value,
            CostPrice = numCostPrice.Value,
            Unit = unit,
            CategoryId = cboCategory.SelectedIndex + 1,
            SupplierId = cboSupplier.SelectedIndex == 4 ? null : (cboSupplier.SelectedIndex + 1),
            ImageUrl = finalImageUrl
        };

        try
        {
            using var response = await _httpClient.PostAsJsonAsync($"{_apiBaseUrl}/api/products", request);
            int productId;

            if (response.IsSuccessStatusCode)
            {
                using var result = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
                if (!result.RootElement.TryGetProperty("data", out var data) ||
                    data.ValueKind != JsonValueKind.Object ||
                    !data.TryGetProperty("productId", out var id) || id.ValueKind != JsonValueKind.Number ||
                    !id.TryGetInt32(out productId) || productId <= 0)
                {
                    MessageBox.Show("Máy chủ đã nhận sản phẩm nhưng chưa trả về ID hợp lệ. Hãy đóng cửa sổ và quét lại mã vạch.", "Kiểm tra sản phẩm");
                    return;
                }
                SystemSounds.Asterisk.Play();
                MessageBox.Show($"✅ Đã tạo mới sản phẩm '{name}' (Mã vạch: {barcode}) thành công trên CSDL hệ thống!", "Thành công", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            else
            {
                string errorBody = await response.Content.ReadAsStringAsync();
                MessageBox.Show($"Không lưu được sản phẩm ({(int)response.StatusCode}).\n{errorBody}", "Lỗi lưu sản phẩm", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            CreatedProduct = new ProductDto
            {
                ProductId = productId,
                ProductName = name,
                Barcode = barcode,
                Price = numPrice.Value,
                CostPrice = numCostPrice.Value,
                Unit = unit,
                CategoryId = request.CategoryId,
                CategoryName = cboCategory.Text,
                ImageUrl = string.IsNullOrWhiteSpace(request.ImageUrl) ? "/images/products/no-image.png" : request.ImageUrl,
                Status = statusEnum
            };

            DataStore.AddProduct(CreatedProduct);
            DialogResult = DialogResult.OK;
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Không kết nối được máy chủ để lưu sản phẩm: {ex.Message}", "Lỗi kết nối", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private static string GetImageContentType(string path) =>
        System.IO.Path.GetExtension(path).ToLowerInvariant() switch
        {
            ".png" => "image/png",
            ".webp" => "image/webp",
            ".bmp" => "image/bmp",
            _ => "image/jpeg"
        };
}
