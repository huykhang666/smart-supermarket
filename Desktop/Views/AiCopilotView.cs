using System;
using System.Drawing;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using FontAwesome.Sharp;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using Color = System.Drawing.Color;
using Size = System.Drawing.Size;

namespace Desktop.Views;

public class AiCopilotView : UserControl
{
    private TabControl tabControl = null!;
    private TabPage tabForecast = null!;
    private TabPage tabRevenue = null!;
    private TabPage tabProducts = null!;

    private RichTextBox rtbForecast = null!;
    private DataGridView dgvForecast = null!;
    private TableLayoutPanel forecastResultLayout = null!;
    private RichTextBox rtbRevenue = null!;
    private RichTextBox rtbProducts = null!;
    private DataGridView dgvRevenue = null!;
    private DataGridView dgvProducts = null!;
    private TableLayoutPanel revenueResultLayout = null!;
    private TableLayoutPanel productsResultLayout = null!;

    private Button btnForecast = null!;
    private Button btnRevenue = null!;
    private Button btnProducts = null!;
    private Button btnExportForecast = null!;
    private Button btnExportRevenue = null!;
    private Button btnExportProducts = null!;

    private NumericUpDown numForecastDays = null!;
    private DateTimePicker dtpRevenueStart = null!;
    private DateTimePicker dtpRevenueEnd = null!;
    private NumericUpDown numProductTopN = null!;
    private NumericUpDown numProductDays = null!;

    private Label lblStatusForecast = null!;
    private Label lblStatusRevenue = null!;
    private Label lblStatusProducts = null!;

    private readonly HttpClient _httpClient = new() { Timeout = TimeSpan.FromSeconds(90) };
    private readonly string _apiBaseUrl = AppTheme.ApiBaseUrl;
    private CancellationTokenSource? _cts;

    public AiCopilotView()
    {
        QuestPDF.Settings.License = LicenseType.Community;
        InitializeComponent();
    }

    private void InitializeComponent()
    {
        this.Dock = DockStyle.Fill;
        this.BackColor = AppTheme.BackgroundGray;
        this.Padding = new Padding(20);

        var pnlHeader = new Panel { Dock = DockStyle.Top, Height = 64, BackColor = Color.Transparent };

        var lblTitle = new Label
        {
            Text = "🤖 Trợ Lý AI Bán Lẻ & Dự Báo Thông Minh",
            Font = AppTheme.FontH1,
            ForeColor = AppTheme.TextPrimary,
            Location = new Point(0, 4),
            AutoSize = true
        };
        var lblSub = new Label
        {
            Text = "Phân tích dữ liệu thực tế từ CSDL siêu thị, dự báo nhập hàng và tối ưu rủi ro tồn kho",
            Font = AppTheme.FontCaption,
            ForeColor = AppTheme.TextSecondary,
            Location = new Point(2, 36),
            AutoSize = true
        };
        pnlHeader.Controls.Add(lblTitle);
        pnlHeader.Controls.Add(lblSub);

        tabControl = new TabControl
        {
            Dock = DockStyle.Fill,
            Font = AppTheme.FontBodyBold,
            Padding = new Point(14, 7),
            SizeMode = TabSizeMode.Normal
        };

        tabForecast = CreateAiTab("📦  Dự Báo Nhập Hàng");
        tabRevenue  = CreateAiTab("📊  Báo Cáo Doanh Thu");
        tabProducts = CreateAiTab("🏆  Phân Tích Sản Phẩm");

        BuildForecastTab();
        BuildRevenueTab();
        BuildProductsTab();

        tabControl.TabPages.Add(tabForecast);
        tabControl.TabPages.Add(tabRevenue);
        tabControl.TabPages.Add(tabProducts);

        this.Controls.Add(tabControl);
        this.Controls.Add(pnlHeader);
    }

    private void BuildForecastTab()
    {
        tabForecast.BackColor = AppTheme.SurfaceWhite;
        tabForecast.Padding = new Padding(12, 8, 12, 8);

        var pnlOptions = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            MinimumSize = new Size(0, 52),
            BackColor = Color.Transparent,
            Padding = new Padding(4, 10, 4, 8),
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = true
        };

        var lblDays = new Label { Text = "Phân tích dữ liệu bán hàng trong:", Font = AppTheme.FontBody, ForeColor = AppTheme.TextPrimary, AutoSize = true, Margin = new Padding(0, 6, 6, 0) };
        numForecastDays = new NumericUpDown { Size = new Size(70, 28), Minimum = 7, Maximum = 90, Value = 30, Font = AppTheme.FontBody, Margin = new Padding(0, 2, 6, 4) };
        var lblDaysUnit = new Label { Text = "ngày gần nhất", Font = AppTheme.FontBody, ForeColor = AppTheme.TextSecondary, AutoSize = true, Margin = new Padding(0, 6, 12, 0) };

        btnForecast = new Button { Text = "🤖 Dự báo nhập hàng", Size = new Size(220, 32), Margin = new Padding(0, 0, 12, 4) };
        AppTheme.ApplyPrimaryButton(btnForecast);
        AppTheme.FitToolbarButton(btnForecast);
        btnForecast.Click += async (s, e) => await RunForecastAsync();
        btnExportForecast = CreatePdfButton(() => ExportAiPdf("Dự báo nhập hàng", dgvForecast, rtbForecast));

        lblStatusForecast = new Label { Text = "", Font = AppTheme.FontCaption, ForeColor = AppTheme.TextSecondary, AutoSize = true, Margin = new Padding(0, 6, 0, 0) };

        pnlOptions.Controls.Add(lblDays);
        pnlOptions.Controls.Add(numForecastDays);
        pnlOptions.Controls.Add(lblDaysUnit);
        pnlOptions.Controls.Add(btnForecast);
        pnlOptions.Controls.Add(btnExportForecast);
        pnlOptions.Controls.Add(lblStatusForecast);

        var forecastResults = CreateResultsLayout(out rtbForecast, out dgvForecast, out forecastResultLayout,
            "DỰ BÁO NHẬP HÀNG", "Bảng đề xuất nhập hàng, xu hướng bán và nhận xét rủi ro tồn kho",
            "Chọn số ngày phân tích, sau đó chạy AI để xem bảng dự báo và nhận xét.");
        tabForecast.Controls.Add(forecastResults);
        tabForecast.Controls.Add(pnlOptions);
    }

    private static TabPage CreateAiTab(string title) => new(title)
    {
        BackColor = AppTheme.SurfaceWhite,
        Padding = new Padding(16, 12, 16, 14)
    };

    private static Button CreatePdfButton(Action export)
    {
        var button = new Button { Text = "📄 Xuất PDF", Size = new Size(125, 32), Margin = new Padding(0, 0, 10, 4), Enabled = false };
        AppTheme.ApplySecondaryButton(button);
        AppTheme.FitToolbarButton(button);
        button.Click += (s, e) => export();
        return button;
    }

    private static void ExportAiPdf(string reportTitle, DataGridView grid, RichTextBox narrative)
    {
        using var dialog = new SaveFileDialog
        {
            Title = "Lưu báo cáo AI dạng PDF",
            Filter = "Tệp PDF (*.pdf)|*.pdf",
            FileName = $"{MakeSafeFileName(reportTitle)}_{DateTime.Now:yyyyMMdd_HHmm}.pdf",
            AddExtension = true,
            DefaultExt = "pdf",
            OverwritePrompt = true
        };
        if (dialog.ShowDialog() != DialogResult.OK) return;

        try
        {
            var columns = grid.Columns.Cast<DataGridViewColumn>().ToList();
            var rows = grid.Rows.Cast<DataGridViewRow>().Where(row => !row.IsNewRow).ToList();
            string notes = narrative.Text.Trim();
            Document.Create(document => document.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(32);
                page.DefaultTextStyle(style => style.FontFamily("Segoe UI").FontSize(9).FontColor(Colors.Grey.Darken4));
                page.Header().Column(header =>
                {
                    header.Item().Text("KATQ SMART · TRỢ LÝ AI BÁN LẺ").FontSize(9).Bold().FontColor(Colors.Blue.Darken2);
                    header.Item().PaddingTop(5).Text(reportTitle).FontSize(18).Bold().FontColor(Colors.Blue.Darken4);
                    header.Item().PaddingBottom(12).Text($"Xuất lúc {DateTime.Now:dd/MM/yyyy HH:mm}").FontSize(8).FontColor(Colors.Grey.Darken1);
                });
                page.Content().Column(content =>
                {
                    if (columns.Count > 0 && rows.Count > 0)
                    {
                        content.Item().PaddingBottom(14).Table(table =>
                        {
                            table.ColumnsDefinition(definition =>
                            {
                                foreach (var _ in columns) definition.RelativeColumn();
                            });
                            table.Header(header =>
                            {
                                foreach (var column in columns)
                                    header.Cell().Background(Colors.Blue.Lighten4).Border(0.5f).BorderColor(Colors.Blue.Lighten2).Padding(5).Text(column.HeaderText).Bold();
                            });
                            foreach (var row in rows)
                            {
                                foreach (var column in columns)
                                    table.Cell().BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten2).Padding(5).Text(Convert.ToString(row.Cells[column.Index].Value) ?? string.Empty);
                            }
                        });
                    }

                    if (!string.IsNullOrWhiteSpace(notes))
                    {
                        content.Item().Text("NHẬN XÉT & ĐỀ XUẤT").FontSize(11).Bold().FontColor(Colors.Blue.Darken3);
                        foreach (string line in notes.Split(new[] { "\r\n", "\n" }, StringSplitOptions.None))
                        {
                            if (!string.IsNullOrWhiteSpace(line)) content.Item().PaddingBottom(3).Text(line);
                        }
                    }
                });
                page.Footer().AlignRight().Text(text =>
                {
                    text.Span("Trang ");
                    text.CurrentPageNumber();
                    text.Span(" / ");
                    text.TotalPages();
                });
            })).GeneratePdf(dialog.FileName);

            MessageBox.Show($"Đã xuất báo cáo PDF:\n{dialog.FileName}", "Xuất PDF thành công", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Không xuất được PDF: {ex.Message}", "Lỗi xuất PDF", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private static string MakeSafeFileName(string value)
    {
        foreach (char invalid in System.IO.Path.GetInvalidFileNameChars()) value = value.Replace(invalid, '_');
        return value.Replace(' ', '_');
    }

    private static Panel CreateResultsLayout(
        out RichTextBox narrative,
        out DataGridView grid,
        out TableLayoutPanel layout,
        string title,
        string subtitle,
        string placeholder)
    {
        narrative = new RichTextBox
        {
            Dock = DockStyle.Fill,
            Font = new Font("Segoe UI", 10.5f),
            BackColor = AppTheme.SurfaceWhite,
            ForeColor = AppTheme.TextPrimary,
            BorderStyle = BorderStyle.None,
            ReadOnly = true,
            ScrollBars = RichTextBoxScrollBars.Vertical,
            DetectUrls = true,
            Text = placeholder,
            Padding = new Padding(4)
        };

        grid = new DataGridView
        {
            Dock = DockStyle.Fill,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
            AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.AllCells,
            ScrollBars = ScrollBars.Vertical,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            MultiSelect = false,
            DefaultCellStyle = { WrapMode = DataGridViewTriState.True },
            Visible = false
        };
        AppTheme.ApplyGridStyle(grid);
        grid.DefaultCellStyle.WrapMode = DataGridViewTriState.True;
        grid.RowTemplate.Height = 42;

        layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            BackColor = AppTheme.SurfaceWhite,
            ColumnCount = 1,
            RowCount = 3,
            Padding = new Padding(18, 14, 18, 14),
            Margin = new Padding(0)
        };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 66));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 60));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 40));

        var heading = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            BackColor = Color.FromArgb(245, 249, 253),
            Padding = new Padding(12, 7, 12, 6),
            Margin = new Padding(0, 0, 0, 8),
            ColumnCount = 1,
            RowCount = 2
        };
        heading.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        heading.RowStyles.Add(new RowStyle(SizeType.Absolute, 24));
        heading.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        var titleLabel = new Label { Text = title, Dock = DockStyle.Fill, Font = new Font("Segoe UI", 10.5f, FontStyle.Bold), ForeColor = AppTheme.TextPrimary, TextAlign = ContentAlignment.MiddleLeft };
        var subtitleLabel = new Label { Text = subtitle, Dock = DockStyle.Fill, Font = AppTheme.FontCaption, ForeColor = AppTheme.TextSecondary, AutoEllipsis = true, TextAlign = ContentAlignment.MiddleLeft };
        heading.Controls.Add(titleLabel, 0, 0);
        heading.Controls.Add(subtitleLabel, 0, 1);

        var narrativeCard = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = Color.White,
            BorderStyle = BorderStyle.FixedSingle,
            Padding = new Padding(10, 6, 10, 6),
            Margin = new Padding(0, 6, 0, 0)
        };
        var narrativeTitle = new Label
        {
            Text = "NHẬN XÉT & ĐỀ XUẤT",
            Dock = DockStyle.Top,
            Height = 26,
            Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
            ForeColor = Color.FromArgb(22, 91, 145),
            TextAlign = ContentAlignment.MiddleLeft
        };
        narrativeCard.Controls.Add(narrative);
        narrativeCard.Controls.Add(narrativeTitle);
        layout.Controls.Add(heading, 0, 0);
        layout.Controls.Add(grid, 0, 1);
        layout.Controls.Add(narrativeCard, 0, 2);

        var card = new Panel { Dock = DockStyle.Fill, BackColor = AppTheme.SurfaceWhite, Margin = new Padding(0, 8, 0, 0) };
        AppTheme.ApplyCardPanel(card, 10);
        card.Controls.Add(layout);
        return card;
    }

    private void BuildRevenueTab()
    {
        tabRevenue.BackColor = AppTheme.SurfaceWhite;
        tabRevenue.Padding = new Padding(12, 8, 12, 8);

        var pnlOptions = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            MinimumSize = new Size(0, 52),
            BackColor = Color.Transparent,
            Padding = new Padding(4, 10, 4, 8),
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = true
        };

        var lblFrom = new Label { Text = "Từ ngày:", Font = AppTheme.FontBody, ForeColor = AppTheme.TextPrimary, AutoSize = true, Margin = new Padding(0, 6, 6, 0) };
        dtpRevenueStart = new DateTimePicker { Size = new Size(130, 28), Font = AppTheme.FontBody, Value = DateTime.Today.AddDays(-30), Margin = new Padding(0, 2, 8, 4) };

        var lblTo = new Label { Text = "đến:", Font = AppTheme.FontBody, ForeColor = AppTheme.TextPrimary, AutoSize = true, Margin = new Padding(0, 6, 6, 0) };
        dtpRevenueEnd = new DateTimePicker { Size = new Size(130, 28), Font = AppTheme.FontBody, Value = DateTime.Today, Margin = new Padding(0, 2, 12, 4) };

        btnRevenue = new Button { Text = "🤖 Tạo Báo Cáo AI", Size = new Size(180, 32), Margin = new Padding(0, 0, 12, 4) };
        AppTheme.ApplyPrimaryButton(btnRevenue);
        AppTheme.FitToolbarButton(btnRevenue);
        btnRevenue.Click += async (s, e) => await RunRevenueReportAsync();
        btnExportRevenue = CreatePdfButton(() => ExportAiPdf("Báo cáo doanh thu", dgvRevenue, rtbRevenue));

        lblStatusRevenue = new Label { Text = "", Font = AppTheme.FontCaption, ForeColor = AppTheme.TextSecondary, AutoSize = true, Margin = new Padding(0, 6, 0, 0) };

        pnlOptions.Controls.Add(lblFrom);
        pnlOptions.Controls.Add(dtpRevenueStart);
        pnlOptions.Controls.Add(lblTo);
        pnlOptions.Controls.Add(dtpRevenueEnd);
        pnlOptions.Controls.Add(btnRevenue);
        pnlOptions.Controls.Add(btnExportRevenue);
        pnlOptions.Controls.Add(lblStatusRevenue);

        tabRevenue.Controls.Add(CreateResultsLayout(out rtbRevenue, out dgvRevenue, out revenueResultLayout,
            "BÁO CÁO DOANH THU", "Số liệu theo khoảng thời gian đã chọn, kèm diễn giải và điểm cần chú ý",
            "Chọn khoảng thời gian rồi bấm Tạo Báo Cáo AI để xem kết quả."));
        tabRevenue.Controls.Add(pnlOptions);
    }

    private void BuildProductsTab()
    {
        tabProducts.BackColor = AppTheme.SurfaceWhite;
        tabProducts.Padding = new Padding(12, 8, 12, 8);

        var pnlOptions = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            MinimumSize = new Size(0, 52),
            BackColor = Color.Transparent,
            Padding = new Padding(4, 10, 4, 8),
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = true
        };

        var lblTop = new Label { Text = "Top", Font = AppTheme.FontBody, ForeColor = AppTheme.TextPrimary, AutoSize = true, Margin = new Padding(0, 6, 4, 0) };
        numProductTopN = new NumericUpDown { Size = new Size(60, 28), Minimum = 5, Maximum = 50, Value = 10, Font = AppTheme.FontBody, Margin = new Padding(0, 2, 6, 4) };
        var lblSP = new Label { Text = "sản phẩm trong", Font = AppTheme.FontBody, ForeColor = AppTheme.TextPrimary, AutoSize = true, Margin = new Padding(0, 6, 6, 0) };
        numProductDays = new NumericUpDown { Size = new Size(60, 28), Minimum = 7, Maximum = 90, Value = 30, Font = AppTheme.FontBody, Margin = new Padding(0, 2, 6, 4) };
        var lblDU = new Label { Text = "ngày gần nhất", Font = AppTheme.FontBody, ForeColor = AppTheme.TextSecondary, AutoSize = true, Margin = new Padding(0, 6, 12, 0) };

        btnProducts = new Button { Text = "🤖 Phân Tích AI", Size = new Size(165, 32), Margin = new Padding(0, 0, 12, 4) };
        AppTheme.ApplyPrimaryButton(btnProducts);
        AppTheme.FitToolbarButton(btnProducts);
        btnProducts.Click += async (s, e) => await RunProductAnalysisAsync();
        btnExportProducts = CreatePdfButton(() => ExportAiPdf("Phân tích sản phẩm", dgvProducts, rtbProducts));

        lblStatusProducts = new Label { Text = "", Font = AppTheme.FontCaption, ForeColor = AppTheme.TextSecondary, AutoSize = true, Margin = new Padding(0, 6, 0, 0) };

        pnlOptions.Controls.Add(lblTop);
        pnlOptions.Controls.Add(numProductTopN);
        pnlOptions.Controls.Add(lblSP);
        pnlOptions.Controls.Add(numProductDays);
        pnlOptions.Controls.Add(lblDU);
        pnlOptions.Controls.Add(btnProducts);
        pnlOptions.Controls.Add(btnExportProducts);
        pnlOptions.Controls.Add(lblStatusProducts);

        tabProducts.Controls.Add(CreateResultsLayout(out rtbProducts, out dgvProducts, out productsResultLayout,
            "PHÂN TÍCH SẢN PHẨM", "Xếp hạng sản phẩm, nhận xét sức bán và gợi ý hành động",
            "Chọn số lượng sản phẩm và khoảng ngày rồi bấm Phân Tích AI."));
        tabProducts.Controls.Add(pnlOptions);
    }

    private async Task RunForecastAsync()
    {
        btnForecast.Enabled = false;
        btnExportForecast.Enabled = false;
        lblStatusForecast.Text = "⏳ AI đang phân tích...";
        RenderForecastContent("🤖 Đang phân tích dữ liệu tồn kho...");

        try
        {
            _cts?.Cancel();
            _cts = new CancellationTokenSource();
            await EnsureAuthHeaderAsync();

            var body = JsonSerializer.Serialize(new { daysBack = (int)numForecastDays.Value });
            var response = await _httpClient.PostAsync(
                $"{_apiBaseUrl}/api/v1/ai/import-forecast",
                new StringContent(body, Encoding.UTF8, "application/json"),
                _cts.Token);

            var json = await response.Content.ReadAsStringAsync(_cts.Token);
            if (!response.IsSuccessStatusCode)
                throw new HttpRequestException(ExtractApiError(json, response.StatusCode));
            var content = ExtractAiContent(json);
            RenderForecastContent(content);
            btnExportForecast.Enabled = true;
            lblStatusForecast.Text = $"✅ Hoàn tất lúc {DateTime.Now:HH:mm:ss}";
        }
        catch (TaskCanceledException)
        {
            rtbForecast.Text = "[Đã hủy yêu cầu]";
            lblStatusForecast.Text = "Đã hủy";
        }
        catch (Exception ex)
        {
            RenderForecastContent($"[Lỗi kết nối API]\n{ex.Message}\n\nHãy đảm bảo Backend đang chạy tại {_apiBaseUrl}");
            lblStatusForecast.Text = "❌ Lỗi";
        }
        finally
        {
            btnForecast.Enabled = true;
        }
    }

    private void RenderForecastContent(string content)
    {
        var lines = content.Replace("\r\n", "\n").Split('\n');
        var narrative = new System.Collections.Generic.List<string>();
        var rows = new System.Collections.Generic.List<string[]>();
        string[]? headers = null;
        bool readingTable = false;

        for (int i = 0; i < lines.Length; i++)
        {
            string line = lines[i].Trim();
            if (!readingTable && i + 1 < lines.Length && IsMarkdownTableRow(line) && IsMarkdownSeparator(lines[i + 1]))
            {
                headers = SplitMarkdownRow(line);
                readingTable = true;
                i++;
                continue;
            }

            if (readingTable && IsMarkdownTableRow(line))
            {
                rows.Add(SplitMarkdownRow(line));
                continue;
            }

            if (readingTable) readingTable = false;
            if (line.Length > 0) narrative.Add(FormatMarkdownLine(line));
        }

        dgvForecast.Columns.Clear();
        dgvForecast.Rows.Clear();
        bool hasTable = headers is { Length: > 0 } && rows.Count > 0;
        if (hasTable)
        {
            foreach (string header in headers!)
            {
                var column = new DataGridViewTextBoxColumn
                {
                    HeaderText = header,
                    SortMode = DataGridViewColumnSortMode.NotSortable,
                    MinimumWidth = 80
                };
                string h = header.ToLowerInvariant();
                column.FillWeight = h.Contains("sản phẩm") ? 170 : h.Contains("xu hướng") || h.Contains("đánh giá") ? 190 : 85;
                dgvForecast.Columns.Add(column);
            }

            foreach (string[] row in rows)
            {
                var values = new object[headers!.Length];
                for (int i = 0; i < values.Length; i++)
                    values[i] = i < row.Length ? row[i] : string.Empty;
                dgvForecast.Rows.Add(values);
            }
            dgvForecast.ClearSelection();
            if (dgvForecast.Rows.Count > 0) dgvForecast.FirstDisplayedScrollingRowIndex = 0;
            forecastResultLayout.RowStyles[1].Height = 60;
            forecastResultLayout.RowStyles[1].SizeType = SizeType.Percent;
            forecastResultLayout.RowStyles[2].Height = 40;
            forecastResultLayout.RowStyles[2].SizeType = SizeType.Percent;
            dgvForecast.Visible = true;
        }
        else
        {
            forecastResultLayout.RowStyles[1].Height = 0;
            forecastResultLayout.RowStyles[1].SizeType = SizeType.Percent;
            forecastResultLayout.RowStyles[2].Height = 100;
            forecastResultLayout.RowStyles[2].SizeType = SizeType.Percent;
            dgvForecast.Visible = false;
        }

        RenderNarrative(rtbForecast, narrative);
    }

    private static bool IsMarkdownTableRow(string line) =>
        line.Length >= 3 && line.Contains('|') && line.Count(c => c == '|') >= 2;

    private static bool IsMarkdownSeparator(string line)
    {
        string value = line.Trim().Trim('|').Replace(" ", string.Empty);
        return value.Length > 0 && value.Contains('-') && value.All(c => c is '-' or ':' or '|');
    }

    private static string[] SplitMarkdownRow(string line) =>
        line.Trim().Trim('|').Split('|').Select(cell => FormatMarkdownLine(cell.Trim())).ToArray();

    private static string FormatMarkdownLine(string line)
    {
        string value = line.Trim();
        while (value.StartsWith('#')) value = value[1..].TrimStart();
        if (value.StartsWith("- ") || value.StartsWith("* ")) value = "• " + value[2..];
        return value.Replace("**", string.Empty).Replace("__", string.Empty).Replace("`", string.Empty);
    }

    private async Task RunRevenueReportAsync()
    {
        btnRevenue.Enabled = false;
        btnExportRevenue.Enabled = false;
        lblStatusRevenue.Text = "⏳ AI đang tạo báo cáo...";
            RenderNarrative(rtbRevenue, new[] { "🤖 Đang phân tích dữ liệu doanh thu và tạo báo cáo..." });

        try
        {
            _cts?.Cancel();
            _cts = new CancellationTokenSource();
            await EnsureAuthHeaderAsync();

            var body = JsonSerializer.Serialize(new
            {
                startDate = dtpRevenueStart.Value.ToString("yyyy-MM-ddT00:00:00"),
                endDate = dtpRevenueEnd.Value.ToString("yyyy-MM-ddT23:59:59")
            });

            var response = await _httpClient.PostAsync(
                $"{_apiBaseUrl}/api/v1/ai/revenue-report",
                new StringContent(body, Encoding.UTF8, "application/json"),
                _cts.Token);

            var json = await response.Content.ReadAsStringAsync(_cts.Token);
            if (!response.IsSuccessStatusCode)
                throw new HttpRequestException(ExtractApiError(json, response.StatusCode));
            var content = ExtractAiContent(json);
            RenderReport(content, rtbRevenue, dgvRevenue, revenueResultLayout);
            btnExportRevenue.Enabled = true;
            lblStatusRevenue.Text = $"✅ Hoàn tất lúc {DateTime.Now:HH:mm:ss}";
        }
        catch (Exception ex)
        {
            RenderNarrative(rtbRevenue, new[] { "⚠️ Không thể tạo báo cáo", ex.Message });
            lblStatusRevenue.Text = "❌ Lỗi";
        }
        finally
        {
            btnRevenue.Enabled = true;
        }
    }

    private async Task RunProductAnalysisAsync()
    {
        btnProducts.Enabled = false;
        btnExportProducts.Enabled = false;
        lblStatusProducts.Text = "⏳ AI đang phân tích...";
            RenderNarrative(rtbProducts, new[] { "🤖 Đang phân tích danh mục sản phẩm bán chạy..." });

        try
        {
            _cts?.Cancel();
            _cts = new CancellationTokenSource();
            await EnsureAuthHeaderAsync();

            var body = JsonSerializer.Serialize(new
            {
                topN = (int)numProductTopN.Value,
                daysBack = (int)numProductDays.Value
            });

            var response = await _httpClient.PostAsync(
                $"{_apiBaseUrl}/api/v1/ai/product-analysis",
                new StringContent(body, Encoding.UTF8, "application/json"),
                _cts.Token);

            var json = await response.Content.ReadAsStringAsync(_cts.Token);
            if (!response.IsSuccessStatusCode)
                throw new HttpRequestException(ExtractApiError(json, response.StatusCode));
            var content = ExtractAiContent(json);
            RenderReport(content, rtbProducts, dgvProducts, productsResultLayout);
            btnExportProducts.Enabled = true;
            lblStatusProducts.Text = $"✅ Hoàn tất lúc {DateTime.Now:HH:mm:ss}";
        }
        catch (Exception ex)
        {
            RenderNarrative(rtbProducts, new[] { "⚠️ Không thể phân tích sản phẩm", ex.Message });
            lblStatusProducts.Text = "❌ Lỗi";
        }
        finally
        {
            btnProducts.Enabled = true;
        }
    }

    private Task EnsureAuthHeaderAsync()
    {
        if (string.IsNullOrWhiteSpace(CurrentSession.Token))
            throw new InvalidOperationException("Phiên đăng nhập chưa có token. Hãy đăng xuất rồi đăng nhập lại bằng tài khoản Admin hoặc Manager.");

        _httpClient.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", CurrentSession.Token);
        return Task.CompletedTask;
    }

    private static string ExtractApiError(string json, System.Net.HttpStatusCode statusCode)
    {
        try
        {
            using var doc = JsonDocument.Parse(json);
            if (doc.RootElement.TryGetProperty("message", out var message) && message.ValueKind == JsonValueKind.String)
                return $"API trả {(int)statusCode}: {message.GetString()}";
            if (doc.RootElement.TryGetProperty("title", out var title) && title.ValueKind == JsonValueKind.String)
                return $"API trả {(int)statusCode}: {title.GetString()}";
        }
        catch { }
        return $"API trả {(int)statusCode}: {json}";
    }

    private static string ExtractAiContent(string json)
    {
        try
        {
            using var doc = JsonDocument.Parse(json);
            if (doc.RootElement.TryGetProperty("data", out var data))
            {
                if (data.TryGetProperty("content", out var content))
                    return content.GetString() ?? json;
            }
            if (doc.RootElement.TryGetProperty("message", out var message) && message.ValueKind == JsonValueKind.String)
                return message.GetString() ?? json;
            return json;
        }
        catch
        {
            return json;
        }
    }

    private static void RenderReport(string content, RichTextBox narrative, DataGridView grid, TableLayoutPanel layout)
    {
        var lines = content.Replace("\r\n", "\n").Split('\n');
        var narrativeLines = new System.Collections.Generic.List<string>();
        var tables = new System.Collections.Generic.List<(string[] Headers, System.Collections.Generic.List<string[]> Rows)>();

        for (int i = 0; i < lines.Length; i++)
        {
            string line = lines[i].Trim();
            if (!IsMarkdownTableRow(line) || i + 1 >= lines.Length || !IsMarkdownSeparator(lines[i + 1]))
            {
                if (line.Length > 0) narrativeLines.Add(FormatMarkdownLine(line));
                continue;
            }

            string[] headers = SplitMarkdownRow(line);
            var rows = new System.Collections.Generic.List<string[]>();
            i++;
            while (i + 1 < lines.Length && IsMarkdownTableRow(lines[i + 1].Trim()))
                rows.Add(SplitMarkdownRow(lines[++i].Trim()));
            if (rows.Count > 0) tables.Add((headers, rows));
        }

        grid.Columns.Clear();
        grid.Rows.Clear();
        if (tables.Count > 0)
        {
            var table = tables[0];
            foreach (string header in table.Headers)
            {
                grid.Columns.Add(new DataGridViewTextBoxColumn
                {
                    HeaderText = header,
                    SortMode = DataGridViewColumnSortMode.NotSortable,
                    MinimumWidth = 85,
                    FillWeight = GetColumnWeight(header)
                });
            }

            foreach (string[] row in table.Rows)
            {
                var values = new object[table.Headers.Length];
                for (int i = 0; i < values.Length; i++) values[i] = i < row.Length ? row[i] : string.Empty;
                grid.Rows.Add(values);
            }
            grid.ClearSelection();
            if (grid.Rows.Count > 0) grid.FirstDisplayedScrollingRowIndex = 0;
            grid.Visible = true;
            layout.RowStyles[1].Height = 60;
            layout.RowStyles[2].Height = 40;
        }
        else
        {
            grid.Visible = false;
            layout.RowStyles[1].Height = 0;
            layout.RowStyles[2].Height = 100;
        }

        var remaining = new System.Collections.Generic.List<string>(narrativeLines);
        foreach (var table in tables.Skip(1))
        {
            remaining.Add($"Bảng bổ sung: {string.Join(" • ", table.Headers)}");
            foreach (string[] row in table.Rows)
                remaining.Add("• " + string.Join("  |  ", row));
        }
        RenderNarrative(narrative, remaining);
    }

    private static void RenderNarrative(RichTextBox box, System.Collections.Generic.IEnumerable<string> lines)
    {
        box.Clear();
        foreach (string rawLine in lines)
        {
            if (string.IsNullOrWhiteSpace(rawLine))
            {
                box.AppendText(Environment.NewLine);
                continue;
            }

            bool heading = IsNarrativeHeading(rawLine);
            string line = FormatMarkdownLine(rawLine);
            int start = box.TextLength;
            box.AppendText(line + Environment.NewLine);
            box.Select(start, line.Length);
            box.SelectionFont = new Font(box.Font, heading ? FontStyle.Bold : FontStyle.Regular);
            box.SelectionColor = heading ? Color.FromArgb(22, 91, 145) : AppTheme.TextPrimary;
            box.SelectionIndent = line.StartsWith("•", StringComparison.Ordinal) ? 12 : 0;
        }
        box.Select(0, 0);
        box.ScrollToCaret();
    }

    private static bool IsNarrativeHeading(string line)
    {
        string value = line.Trim();
        if (value.StartsWith("#", StringComparison.Ordinal) ||
            (value.StartsWith("**", StringComparison.Ordinal) && value.EndsWith("**", StringComparison.Ordinal)))
            return true;

        string plain = FormatMarkdownLine(value).Trim().TrimEnd(':').ToLowerInvariant();
        return plain.StartsWith("nhận xét", StringComparison.Ordinal) ||
               plain.StartsWith("đề xuất", StringComparison.Ordinal) ||
               plain.StartsWith("khuyến nghị", StringComparison.Ordinal) ||
               plain.StartsWith("cảnh báo", StringComparison.Ordinal) ||
               plain.StartsWith("kết luận", StringComparison.Ordinal) ||
               plain.StartsWith("tổng quan", StringComparison.Ordinal) ||
               plain.StartsWith("bảng bổ sung", StringComparison.Ordinal);
    }

    private static int GetColumnWeight(string header)
    {
        string value = header.ToLowerInvariant();
        if (value.Contains("sản phẩm") || value.Contains("mặt hàng")) return 180;
        if (value.Contains("nhận xét") || value.Contains("xu hướng") || value.Contains("đề xuất") || value.Contains("hành động")) return 190;
        if (value.Contains("doanh thu") || value.Contains("số lượng") || value.Contains("giá")) return 100;
        return 85;
    }
}
