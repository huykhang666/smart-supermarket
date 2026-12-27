using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows.Forms;
using Desktop.Services;
using SmartSupermarket.Backend.Domain.Enums;
using SmartSupermarket.Backend.Features.Products.DTOs;

namespace Desktop.Views;

public class ProductsView : UserControl
{
    private enum ViewMode { Table, Card }
    private ViewMode _currentViewMode = ViewMode.Table;

    private Panel pnlHeader = null!;
    private Panel pnlTopBar = null!;
    private TextBox txtSearch = null!;
    private ComboBox cbCategory = null!;
    private ComboBox cbStatus = null!;
    private Button btnSearch = null!;
    private Button btnAddProduct = null!;
    private Button btnBarcodePrint = null!;
    private Button btnExportExcel = null!;

    private Button btnViewTable = null!;
    private Button btnViewCard = null!;

    private DataGridView dgvProducts = null!;
    private FlowLayoutPanel flpCardView = null!;
    private Panel pnlContentContainer = null!;

    private readonly HttpClient _httpClient = new();
    private readonly string _apiBaseUrl = AppTheme.ApiBaseUrl;
    private int _loadRequestVersion;

    public ProductsView()
    {
        InitializeComponent();
        DataStore.ProductAdded += DataStore_ProductAdded;
        LoadDataAsync();
    }

    private void DataStore_ProductAdded(object? sender, ProductDto p)
    {
        if (this.InvokeRequired)
        {
            this.BeginInvoke(new Action(() => DataStore_ProductAdded(sender, p)));
            return;
        }

        // Keep table inserts inside the active filter result.
        string categoryFilter = cbCategory.SelectedIndex > 0 ? cbCategory.SelectedItem?.ToString() ?? "" : "";
        bool matchesCurrentFilters = GetFilteredProducts(
            new[] { p }, txtSearch.Text.Trim(), categoryFilter, cbStatus.SelectedIndex).Any();

        // 1. Update Table View
        bool existsInTable = false;
        foreach (DataGridViewRow row in dgvProducts.Rows)
        {
            if (row.Cells["Barcode"].Value?.ToString() == p.Barcode)
            {
                existsInTable = true;
                break;
            }
        }

        if (matchesCurrentFilters && !existsInTable)
        {
            decimal cost = p.CostPrice ?? 0m;
            decimal marginPercent = p.Price > 0 ? Math.Round(((p.Price - cost) / p.Price) * 100, 1) : 0;
            string marginText = $"{marginPercent}% {(marginPercent < 0 ? "⚠️ Bán Lỗ" : "")}";
            string mfg = p.ManufacturingDate.HasValue ? p.ManufacturingDate.Value.ToString("dd/MM/yyyy") : "-";
            string exp = p.ExpiryDate.HasValue ? p.ExpiryDate.Value.ToString("dd/MM/yyyy") : "-";
            string statusText = p.Status == ProductStatus.Active ? "🟢 Đang bán" : "🔴 Ngừng bán";
            dgvProducts.Rows.Insert(0, p.ProductId, p.Barcode, p.ProductName, p.CategoryName ?? "Chưa phân loại", $"{p.Price:N0} đ", $"{cost:N0} đ", marginText, p.Unit, mfg, exp, statusText);
            _ = SetProductThumbnailAsync(dgvProducts.Rows[0], p.ImageUrl);
        }

        // 2. Refresh Card View if active
        if (_currentViewMode == ViewMode.Card)
        {
            RenderCardView();
        }
    }

    private void InitializeComponent()
    {
        this.Dock = DockStyle.Fill;
        this.BackColor = AppTheme.BackgroundGray;
        this.Padding = new Padding(24);

        // --- 1. Page Header ---
        pnlHeader = new ProductPageBanner();

        // --- 2. Top Bar (Search & Actions Card) ---
        pnlTopBar = new Panel
        {
            Dock = DockStyle.Top,
            Height = 100,
            BackColor = AppTheme.SurfaceWhite,
            Padding = new Padding(12, 10, 12, 10),
            Margin = new Padding(0, 0, 0, 8)
        };
        pnlTopBar.Padding = new Padding(12, 8, 12, 8);

        // Left Filters Group (FlowLayoutPanel for clean 32px height vertical alignment)
        var pnlFiltersLeft = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 42,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            BackColor = Color.Transparent,
            Padding = new Padding(0, 2, 0, 0),
            AutoScroll = false
        };

        txtSearch = new TextBox
        {
            PlaceholderText = "Tìm tên hoặc mã hàng",
            Font = AppTheme.FontBody,
            Size = new Size(220, 34),
            Margin = new Padding(0, 0, 6, 0),
            BorderStyle = BorderStyle.FixedSingle
        };
        txtSearch.KeyDown += (s, e) =>
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                ApplyFilters();
            }
        };

        cbCategory = new ComboBox
        {
            Size = new Size(210, 34),
            DropDownWidth = 240,
            Margin = new Padding(0, 0, 6, 0)
        };
        AppTheme.ApplyComboBoxStyle(cbCategory, 36);
        cbCategory.Items.AddRange(new object[]
        {
            "Tất cả Danh mục",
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
        cbCategory.SelectedIndex = 0;
        cbCategory.SelectedIndexChanged += (s, e) => ApplyFilters();

        cbStatus = new ComboBox
        {
            Size = new Size(175, 34),
            Margin = new Padding(0, 0, 6, 0)
        };
        AppTheme.ApplyComboBoxStyle(cbStatus, 36);
        cbStatus.Items.AddRange(new object[] { "Tất cả Trạng thái", "Đang bán (Active)", "Ngừng bán (Inactive)" });
        cbStatus.SelectedIndex = 0;
        cbStatus.SelectedIndexChanged += (s, e) => ApplyFilters();

        btnSearch = new Button
        {
            Text = "Tìm",
            Size = new Size(65, 34),
            Margin = new Padding(0),
            Font = AppTheme.FontBodyBold,
            Cursor = Cursors.Hand
        };
        AppTheme.ApplySecondaryButton(btnSearch);
        FitActionButton(btnSearch);
        btnSearch.Click += (s, e) => ApplyFilters();

        pnlFiltersLeft.Controls.Add(txtSearch);
        pnlFiltersLeft.Controls.Add(cbCategory);
        pnlFiltersLeft.Controls.Add(cbStatus);
        pnlFiltersLeft.Controls.Add(btnSearch);

        // Right Actions Group (Docked to Right Edge with AutoSize)
        var pnlActionsRight = new FlowLayoutPanel
        {
            Dock = DockStyle.Bottom,
            Height = 42,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            BackColor = Color.Transparent,
            Padding = new Padding(0, 2, 0, 0)
        };

        // Mode Switch Buttons
        btnViewTable = new Button
        {
            Text = "Bảng",
            Size = new Size(65, 34),
            Margin = new Padding(0, 0, 4, 0),
            Font = AppTheme.FontBody,
            Cursor = Cursors.Hand
        };

        btnViewCard = new Button
        {
            Text = "Thẻ",
            Size = new Size(60, 34),
            Margin = new Padding(0, 0, 8, 0),
            Font = AppTheme.FontBody,
            Cursor = Cursors.Hand
        };

        btnViewTable.Click += (s, e) => SwitchViewMode(ViewMode.Table);
        btnViewCard.Click += (s, e) => SwitchViewMode(ViewMode.Card);

        btnAddProduct = new Button
        {
            Text = "Thêm sản phẩm",
            Size = new Size(155, 34),
            Margin = new Padding(0, 0, 4, 0)
        };
        AppTheme.ApplyPrimaryButton(btnAddProduct);
        FitActionButton(btnAddProduct);
        btnAddProduct.Click += BtnAddProduct_Click;

        btnBarcodePrint = new Button
        {
            Text = "In tem",
            Size = new Size(85, 34),
            Margin = new Padding(0, 0, 4, 0)
        };
        AppTheme.ApplySecondaryButton(btnBarcodePrint);
        FitActionButton(btnBarcodePrint);
        btnBarcodePrint.Click += (s, e) =>
        {
            using var form = new Desktop.Forms.FormBarcodeLabelPrint();
            form.ShowDialog(this.FindForm());
        };

        btnExportExcel = new Button
        {
            Text = "Xuất Excel",
            Size = new Size(110, 34),
            Margin = new Padding(0)
        };
        AppTheme.ApplySecondaryButton(btnExportExcel);
        FitActionButton(btnExportExcel);
        btnExportExcel.Click += (s, e) => AppTheme.ExecuteWithLoading(btnExportExcel, "Đang xuất...", () => ExcelExportService.ExportDataGridViewToExcel(dgvProducts, "Danh Sách Sản Phẩm Siêu Thị", "DanhSachSanPham"));

        pnlActionsRight.Controls.Add(btnViewTable);
        pnlActionsRight.Controls.Add(btnViewCard);
        FitActionButton(btnViewTable);
        FitActionButton(btnViewCard);
        pnlActionsRight.Controls.Add(btnAddProduct);
        pnlActionsRight.Controls.Add(btnBarcodePrint);
        pnlActionsRight.Controls.Add(btnExportExcel);

        pnlTopBar.Controls.Add(pnlFiltersLeft);
        pnlTopBar.Controls.Add(pnlActionsRight);

        // --- 3. Content Container (Table or Card Grid) ---
        pnlContentContainer = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = Color.Transparent,
            Padding = new Padding(0, 10, 0, 0)
        };

        // DataGrid Table View
        dgvProducts = new DataGridView();
        AppTheme.ApplyGridStyle(dgvProducts);
        dgvProducts.Columns.Add("ProductId", "ID");
        dgvProducts.Columns.Add("Barcode", "Mã Vạch");
        dgvProducts.Columns.Add("ProductName", "Tên Sản Phẩm");
        dgvProducts.Columns.Add("CategoryName", "Danh Mục");
        dgvProducts.Columns.Add("Price", "Giá Bán");
        dgvProducts.Columns.Add("CostPrice", "Giá Vốn");
        dgvProducts.Columns.Add("Margin", "Biên LN");
        dgvProducts.Columns.Add("Unit", "ĐVT");
        dgvProducts.Columns.Add("MfgDate", "Ngày SX");
        dgvProducts.Columns.Add("ExpDate", "Hạn Dùng");
        dgvProducts.Columns.Add("Status", "Trạng Thái");
        // Append the data column and display it first so existing row values keep their indices.
        var photo = new DataGridViewImageColumn
        {
            Name = "Photo", HeaderText = "Ảnh", Width = 76,
            AutoSizeMode = DataGridViewAutoSizeColumnMode.None,
            ImageLayout = DataGridViewImageCellLayout.Zoom, SortMode = DataGridViewColumnSortMode.NotSortable
        };
        photo.DefaultCellStyle.NullValue = ProductThumbnailCache.Placeholder;
        dgvProducts.Columns.Add(photo);
        photo.DisplayIndex = 0;
        dgvProducts.RowTemplate.Height = 62;
        dgvProducts.ColumnHeadersDefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;

        dgvProducts.Columns["ProductId"].FillWeight = 5;
        dgvProducts.Columns["ProductId"].MinimumWidth = 45;
        dgvProducts.Columns["Barcode"].FillWeight = 12;
        dgvProducts.Columns["Barcode"].MinimumWidth = 95;
        dgvProducts.Columns["ProductName"].FillWeight = 20;
        dgvProducts.Columns["ProductName"].MinimumWidth = 140;
        dgvProducts.Columns["CategoryName"].FillWeight = 13;
        dgvProducts.Columns["CategoryName"].MinimumWidth = 100;
        dgvProducts.Columns["Price"].FillWeight = 10;
        dgvProducts.Columns["Price"].MinimumWidth = 85;
        dgvProducts.Columns["CostPrice"].FillWeight = 10;
        dgvProducts.Columns["CostPrice"].MinimumWidth = 85;
        dgvProducts.Columns["Margin"].FillWeight = 8;
        dgvProducts.Columns["Margin"].MinimumWidth = 70;
        dgvProducts.Columns["Unit"].FillWeight = 6;
        dgvProducts.Columns["Unit"].MinimumWidth = 50;
        dgvProducts.Columns["MfgDate"].FillWeight = 8;
        dgvProducts.Columns["MfgDate"].MinimumWidth = 75;
        dgvProducts.Columns["ExpDate"].FillWeight = 8;
        dgvProducts.Columns["ExpDate"].MinimumWidth = 75;
        dgvProducts.Columns["Status"].FillWeight = 10;
        dgvProducts.Columns["Status"].MinimumWidth = 85;

        // FlowLayoutPanel Card Grid View (Responsive Web-like Grid)
        flpCardView = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoScroll = true,
            BackColor = Color.Transparent,
            WrapContents = true,
            Padding = new Padding(8, 8, 8, 16),
            Visible = false
        };
        flpCardView.Resize += (s, e) => UpdateResponsiveCardLayout();

        pnlContentContainer.Controls.Add(dgvProducts);
        pnlContentContainer.Controls.Add(flpCardView);

        this.Controls.Add(pnlContentContainer);
        this.Controls.Add(pnlTopBar);
        this.Controls.Add(pnlHeader);

        UpdateModeButtonsUI();
    }

    private void SwitchViewMode(ViewMode mode)
    {
        _currentViewMode = mode;
        UpdateModeButtonsUI();

        if (mode == ViewMode.Table)
        {
            flpCardView.Visible = false;
            dgvProducts.Visible = true;
        }
        else
        {
            dgvProducts.Visible = false;
            flpCardView.Visible = true;
            RenderCardView();
        }
    }

    private void UpdateModeButtonsUI()
    {
        void StyleMode(Button button, bool selected)
        {
            button.FlatStyle = FlatStyle.Flat;
            button.FlatAppearance.BorderSize = 1;
            button.FlatAppearance.BorderColor = selected ? AppTheme.Primary : AppTheme.BorderLight;
            button.BackColor = selected ? AppTheme.Primary : AppTheme.SurfaceWhite;
            button.ForeColor = selected ? Color.White : AppTheme.TextPrimary;
            button.FlatAppearance.MouseOverBackColor = selected ? AppTheme.PrimaryHover : AppTheme.PrimarySubtle;
        }
        StyleMode(btnViewTable, _currentViewMode == ViewMode.Table);
        StyleMode(btnViewCard, _currentViewMode == ViewMode.Card);
    }

    private void ApplyFilters()
    {
        if (_currentViewMode == ViewMode.Card)
        {
            RenderCardView();
        }
        else
        {
            LoadDataAsync();
        }
    }

    private async void LoadDataAsync()
    {
        int requestVersion = ++_loadRequestVersion;
        string keyword = txtSearch.Text.Trim();
        string selectedCategory = cbCategory.SelectedIndex > 0 ? cbCategory.SelectedItem?.ToString() ?? "" : "";
        int selectedStatus = cbStatus.SelectedIndex;
        try
        {
            var items = await ProductPageLoader.GetAllAsync(_httpClient, _apiBaseUrl, keyword);
            if (requestVersion != _loadRequestVersion || IsDisposed || dgvProducts.IsDisposed) return;

            dgvProducts.Rows.Clear();
            foreach (var item in items)
            {
                int id = item.TryGetProperty("productId", out var pId) ? pId.GetInt32() : (item.TryGetProperty("id", out var id2) ? id2.GetInt32() : 0);
                string barcode = item.TryGetProperty("barcode", out var pBc) ? (pBc.GetString() ?? "") : "";
                string name = item.TryGetProperty("productName", out var pNm) ? (pNm.GetString() ?? "") : (item.TryGetProperty("name", out var n2) ? (n2.GetString() ?? "") : "");
                string category = item.TryGetProperty("categoryName", out var pCat) && pCat.ValueKind != JsonValueKind.Null ? (pCat.GetString() ?? "Chưa phân loại") : "Chưa phân loại";
                decimal price = item.TryGetProperty("price", out var pPr) ? pPr.GetDecimal() : (item.TryGetProperty("sellingPrice", out var sp) ? sp.GetDecimal() : 0);
                decimal cost = item.TryGetProperty("costPrice", out var pCost) && pCost.ValueKind != JsonValueKind.Null ? pCost.GetDecimal() : 0;
                string unit = item.TryGetProperty("unit", out var pUn) ? (pUn.GetString() ?? "") : "";
                string imageUrl = item.TryGetProperty("imageUrl", out var pImg) && pImg.ValueKind != JsonValueKind.Null ? (pImg.GetString() ?? "") : "";

                string statusText = "🟢 Đang bán";
                if (item.TryGetProperty("status", out var pStatus))
                {
                    if (pStatus.ValueKind == JsonValueKind.Number && pStatus.GetInt32() != 1)
                        statusText = "🔴 Ngừng bán";
                    else if (pStatus.ValueKind == JsonValueKind.String && pStatus.GetString()?.Equals("Active", StringComparison.OrdinalIgnoreCase) == false)
                        statusText = "🔴 Ngừng bán";
                }

                bool isActive = statusText.StartsWith("🟢", StringComparison.Ordinal);
                DateTime? mfgDate = null;
                if (item.TryGetProperty("manufacturingDate", out var pMfg) && pMfg.ValueKind == JsonValueKind.String && DateTime.TryParse(pMfg.GetString(), out var parsedMfg))
                {
                    mfgDate = parsedMfg;
                }

                DateTime? expDate = null;
                if (item.TryGetProperty("expiryDate", out var pExp) && pExp.ValueKind == JsonValueKind.String && DateTime.TryParse(pExp.GetString(), out var parsedExp))
                {
                    expDate = parsedExp;
                }

                string mfgText = mfgDate.HasValue ? mfgDate.Value.ToString("dd/MM/yyyy") : "-";
                string expText = expDate.HasValue ? expDate.Value.ToString("dd/MM/yyyy") : "-";
                if (expDate.HasValue)
                {
                    if (expDate.Value < DateTime.UtcNow) expText += " ❌ Hết hạn";
                    else if ((expDate.Value - DateTime.UtcNow).TotalDays <= 30) expText += " ⚠️ Cận date";
                }

                decimal marginPercent = price > 0 ? Math.Round(((price - cost) / price) * 100, 1) : 0;
                string marginText = $"{marginPercent}% {(marginPercent < 0 ? "⚠️ Bán Lỗ" : "")}";

                var product = new ProductDto
                {
                    ProductId = id,
                    Barcode = barcode,
                    ProductName = name,
                    CategoryName = category,
                    Status = isActive ? ProductStatus.Active : ProductStatus.Inactive,
                    Price = price,
                    CostPrice = cost,
                    Unit = unit,
                    ImageUrl = imageUrl,
                    ManufacturingDate = mfgDate,
                    ExpiryDate = expDate
                };
                bool matchesFilters =
                    (string.IsNullOrWhiteSpace(keyword) ||
                     name.Contains(keyword, StringComparison.OrdinalIgnoreCase) ||
                     barcode.Contains(keyword, StringComparison.OrdinalIgnoreCase)) &&
                    (string.IsNullOrWhiteSpace(selectedCategory) ||
                     category.Equals(selectedCategory, StringComparison.OrdinalIgnoreCase)) &&
                    (selectedStatus == 0 || (selectedStatus == 1 && isActive) || (selectedStatus == 2 && !isActive));

                if (matchesFilters)
                {
                    int rowIndex = dgvProducts.Rows.Add(id, barcode, name, category, $"{price:N0} đ", $"{cost:N0} đ", marginText, unit, mfgText, expText, statusText);
                    _ = SetProductThumbnailAsync(dgvProducts.Rows[rowIndex], imageUrl);
                }
                DataStore.AddProduct(product);

                if (!matchesFilters)
                    continue;
            }
            if (_currentViewMode == ViewMode.Card) RenderCardView();
            return;
        }
        catch
        {
            // API Connection offline or loading error
        }

        // Load stored products from DataStore if grid is empty
        if (requestVersion != _loadRequestVersion || IsDisposed || dgvProducts.IsDisposed) return;
        if (DataStore.Products.Count > 0)
        {
            dgvProducts.Rows.Clear();
            foreach (var p in GetFilteredProducts(DataStore.Products, keyword, selectedCategory, selectedStatus))
            {
                decimal cost = p.CostPrice ?? 0m;
                decimal marginPercent = p.Price > 0 ? Math.Round(((p.Price - cost) / p.Price) * 100, 1) : 0;
                string marginText = $"{marginPercent}% {(marginPercent < 0 ? "⚠️ Bán Lỗ" : "")}";
                string mfg = p.ManufacturingDate.HasValue ? p.ManufacturingDate.Value.ToString("dd/MM/yyyy") : "-";
                string exp = p.ExpiryDate.HasValue ? p.ExpiryDate.Value.ToString("dd/MM/yyyy") : "-";
                string statusText = p.Status == ProductStatus.Active ? "🟢 Đang bán" : "🔴 Ngừng bán";
                int rowIndex = dgvProducts.Rows.Add(p.ProductId, p.Barcode, p.ProductName, p.CategoryName ?? "Chưa phân loại", $"{p.Price:N0} đ", $"{cost:N0} đ", marginText, p.Unit, mfg, exp, statusText);
                _ = SetProductThumbnailAsync(dgvProducts.Rows[rowIndex], p.ImageUrl);
            }
        }

        if (_currentViewMode == ViewMode.Card)
        {
            RenderCardView();
        }
    }

    private int _lastCalculatedCardWidth = 0;

    private async Task SetProductThumbnailAsync(DataGridViewRow row, string? url)
    {
        row.Cells["Photo"].Value = ProductThumbnailCache.Placeholder;
        var image = await ProductThumbnailCache.LoadAsync(url);
        if (image is not null && !IsDisposed && !dgvProducts.IsDisposed && row.DataGridView == dgvProducts)
            row.Cells["Photo"].Value = image;
    }

    private int CalculateResponsiveCardWidth(out int columns, out int gap)
    {
        gap = 14;
        int scrollbarAllowance = SystemInformation.VerticalScrollBarWidth + 8;
        int availableWidth = flpCardView.ClientSize.Width - flpCardView.Padding.Horizontal - scrollbarAllowance;
        if (availableWidth < 260) availableWidth = 260;

        int minCardWidth = 300;
        columns = Math.Clamp((availableWidth + gap) / (minCardWidth + gap), 1, 5);

        int totalGaps = (columns - 1) * gap;
        int cardWidth = Math.Max(1, (availableWidth - totalGaps) / columns);
        return cardWidth;
    }

    private void UpdateResponsiveCardLayout()
    {
        if (_currentViewMode != ViewMode.Card || flpCardView.Controls.Count == 0) return;

        int cardWidth = CalculateResponsiveCardWidth(out int columns, out int gap);
        if (cardWidth == _lastCalculatedCardWidth) return;
        _lastCalculatedCardWidth = cardWidth;

        flpCardView.SuspendLayout();
        try
        {
            int index = 0;
            foreach (Control ctrl in flpCardView.Controls)
            {
                if (ctrl is Panel card && card.Tag is ProductDto)
                {
                    int colIndex = index % columns;
                    int rightMargin = (colIndex == columns - 1) ? 0 : gap;
                    card.Margin = new Padding(0, 0, rightMargin, gap);

                    if (card.Width != cardWidth)
                    {
                        card.Width = cardWidth;
                        AdjustCardInnerControls(card, cardWidth);
                    }
                    index++;
                }
            }
        }
        finally
        {
            flpCardView.ResumeLayout(true);
        }
    }

    private void AdjustCardInnerControls(Panel card, int cardWidth)
    {
        foreach (Control c in card.Controls)
        {
            switch (c.Name)
            {
                case "picProduct":
                    c.Width = cardWidth - 16;
                    break;
                case "pnlCategoryBar":
                    c.Width = cardWidth - 16;
                    break;
                case "lblName":
                case "lblPrice":
                case "lblCostMargin":
                case "pnlDivider":
                case "lblIdBarcode":
                    c.Width = cardWidth - 20;
                    break;
            }
        }
    }

    private void RenderCardView()
    {
        foreach (Control control in flpCardView.Controls.Cast<Control>().ToArray()) control.Dispose();
        flpCardView.Controls.Clear();
        string kw = txtSearch.Text.Trim();

        string selectedCat = cbCategory.SelectedIndex > 0 ? cbCategory.SelectedItem?.ToString() ?? "" : "";
        var list = GetFilteredProducts(DataStore.Products, kw, selectedCat, cbStatus.SelectedIndex).ToList();
        if (list.Count == 0)
        {
            var pnlEmpty = new Panel
            {
                Size = new Size(flpCardView.Width - 40, 140),
                BackColor = AppTheme.SurfaceWhite,
                Margin = new Padding(10)
            };
            AppTheme.ApplyCardPanel(pnlEmpty);
            var lblEmpty = new Label
            {
                Text = "📦 Không tìm thấy sản phẩm nào phù hợp.\n(Hãy thử tìm từ khóa khác hoặc bấm '➕ Thêm Sản Phẩm')",
                Font = AppTheme.FontBodyBold,
                ForeColor = AppTheme.TextSecondary,
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleCenter
            };
            pnlEmpty.Controls.Add(lblEmpty);
            flpCardView.Controls.Add(pnlEmpty);
            return;
        }

        int cardWidth = CalculateResponsiveCardWidth(out int columns, out int gap);
        _lastCalculatedCardWidth = cardWidth;

        flpCardView.SuspendLayout();
        try
        {
            for (int i = 0; i < list.Count; i++)
            {
                var p = list[i];
                int colIndex = i % columns;
                int rightMargin = (colIndex == columns - 1) ? 0 : gap;
                var card = CreateProductCard(p, cardWidth, rightMargin, gap);
                flpCardView.Controls.Add(card);
            }
        }
        finally
        {
            flpCardView.ResumeLayout(true);
        }
    }

    private static IEnumerable<ProductDto> GetFilteredProducts(
        IEnumerable<ProductDto> source, string keyword, string category, int status)
    {
        var products = source;
        if (!string.IsNullOrWhiteSpace(keyword))
            products = products.Where(p => p.ProductName.Contains(keyword, StringComparison.OrdinalIgnoreCase) ||
                                           p.Barcode.Contains(keyword, StringComparison.OrdinalIgnoreCase));
        if (!string.IsNullOrWhiteSpace(category))
            products = products.Where(p => string.Equals(p.CategoryName?.Trim(), category.Trim(), StringComparison.OrdinalIgnoreCase));
        if (status == 1)
            products = products.Where(p => p.Status == ProductStatus.Active);
        else if (status == 2)
            products = products.Where(p => p.Status == ProductStatus.Inactive);
        return products;
    }

    private static void FitActionButton(Button button)
    {
        button.AutoSize = true;
        button.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        button.MinimumSize = new Size(60, 36);
        button.Margin = new Padding(0, 0, 8, 0);
        button.Padding = new Padding(10, 3, 10, 3);
    }

    private Panel CreateProductCard(ProductDto p, int cardWidth, int rightMargin, int gap)
    {
        var card = new Panel
        {
            Width = cardWidth, Height = 412, BackColor = AppTheme.SurfaceWhite,
            Margin = new Padding(0, 0, rightMargin, gap), Tag = p, Cursor = Cursors.Hand
        };
        card.Paint += (_, e) =>
        {
            if (card.Width < 3 || card.Height < 3) return;
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using var path = AppTheme.GetRoundedPath(new Rectangle(0, 0, card.Width - 1, card.Height - 1), 10);
            using var border = new Pen(AppTheme.BorderLight);
            e.Graphics.DrawPath(border, path);
        };

        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill, Padding = new Padding(12), ColumnCount = 1, RowCount = 6,
            BackColor = Color.Transparent
        };
        foreach (int height in new[] { 200, 58, 28, 36, 28, 28 })
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, height));

        var picture = new ProductHeroPictureBox
        {
            Name = "ProductHero", Dock = DockStyle.Fill, Size = new Size(Math.Max(1, cardWidth - 24), 200),
            BackColor = Color.FromArgb(248, 250, 247), Margin = new Padding(0),
            AccessibleName = p.ProductName
        };
        ImageHelper.LoadProductImageAsync(picture, p.ImageUrl, p.CategoryName, p.ProductName);

        Label MakeLabel(string text, Font font, Color color)
        {
            return new Label
            {
                Text = text, Font = font, ForeColor = color, Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleLeft, AutoEllipsis = true, Margin = new Padding(0)
            };
        }

        var name = MakeLabel(p.ProductName, AppTheme.FontBodyBold, AppTheme.TextPrimary);
        var category = MakeLabel($"{p.CategoryName ?? "Chưa phân loại"}  ·  {p.Unit}", AppTheme.FontCaption, AppTheme.TextSecondary);
        var price = MakeLabel($"{p.Price:N0} đ", AppTheme.FontH2, AppTheme.Primary);
        decimal cost = p.CostPrice ?? 0m;
        var costLabel = MakeLabel($"Giá vốn  {cost:N0} đ", AppTheme.FontCaption, AppTheme.TextSecondary);
        string status = p.IsExpired ? "Hết hạn" : p.IsNearExpiry ? "Cận hạn" : $"Mã {p.Barcode}";
        var footer = MakeLabel(status, AppTheme.FontCaption, p.IsExpired ? AppTheme.Danger : p.IsNearExpiry ? AppTheme.Warning : AppTheme.TextSecondary);
        layout.Controls.Add(picture, 0, 0);
        layout.Controls.Add(name, 0, 1);
        layout.Controls.Add(category, 0, 2);
        layout.Controls.Add(price, 0, 3);
        layout.Controls.Add(costLabel, 0, 4);
        layout.Controls.Add(footer, 0, 5);
        card.Controls.Add(layout);

        var tips = new ToolTip();
        tips.SetToolTip(name, p.ProductName);
        tips.SetToolTip(picture, "Nhấp đúp để xem chi tiết");
        card.Disposed += (_, _) => tips.Dispose();
        foreach (Control control in new Control[] { card, picture, name, category, price, costLabel, footer })
            control.DoubleClick += (_, _) => ShowProductDetailQuick(p);
        return card;
    }

    private void ShowProductDetailQuick(ProductDto p)
    {
        string mfg = p.ManufacturingDate.HasValue ? p.ManufacturingDate.Value.ToString("dd/MM/yyyy") : "N/A";
        string exp = p.ExpiryDate.HasValue ? p.ExpiryDate.Value.ToString("dd/MM/yyyy") : "N/A";
        string msg = $"📦 {p.ProductName}\n" +
                     $"• Barcode: {p.Barcode}\n" +
                     $"• Danh mục: {p.CategoryName}\n" +
                     $"• Giá bán: {p.Price:N0} đ / {p.Unit}\n" +
                     $"• Giá vốn: {p.CostPrice:N0} đ (Lợi nhuận: {p.GrossProfit:N0} đ)\n" +
                     $"• Ngày SX: {mfg} | HSD: {exp}\n" +
                     $"• Trạng thái: {p.StatusName}";
        MessageBox.Show(msg, "Chi tiết sản phẩm", MessageBoxButtons.OK, MessageBoxIcon.Information);
    }

    private void BtnAddProduct_Click(object? sender, EventArgs e)
    {
        var form = new AddProductForm(_httpClient, _apiBaseUrl);
        if (form.ShowDialog(this.FindForm()) == DialogResult.OK)
        {
            if (form.CreatedProduct != null)
            {
                var p = form.CreatedProduct;
                decimal cost = p.CostPrice ?? 0m;
                decimal marginPercent = p.Price > 0 ? Math.Round(((p.Price - cost) / p.Price) * 100, 1) : 0;
                string marginText = $"{marginPercent}% {(marginPercent < 0 ? "⚠️ Bán Lỗ" : "")}";
                string mfg = p.ManufacturingDate.HasValue ? p.ManufacturingDate.Value.ToString("dd/MM/yyyy") : "-";
                string exp = p.ExpiryDate.HasValue ? p.ExpiryDate.Value.ToString("dd/MM/yyyy") : "-";
                string statusText = p.Status == ProductStatus.Active ? "🟢 Đang bán" : "🔴 Ngừng bán";
                dgvProducts.Rows.Insert(0, p.ProductId, p.Barcode, p.ProductName, p.CategoryName ?? "Chưa phân loại", $"{p.Price:N0} đ", $"{cost:N0} đ", marginText, p.Unit, mfg, exp, statusText);
                _ = SetProductThumbnailAsync(dgvProducts.Rows[0], p.ImageUrl);

                if (_currentViewMode == ViewMode.Card)
                {
                    RenderCardView();
                }
            }
            AntdUI.Message.success(this.FindForm() ?? new Form(), "Thêm sản phẩm mới thành công!");
        }
    }
}
