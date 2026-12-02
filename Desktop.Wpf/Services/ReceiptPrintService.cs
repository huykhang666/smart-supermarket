using System;
using System.Collections.Generic;
using System.Linq;
using System.Printing;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using SmartSupermarket.POS.Models;

namespace SmartSupermarket.POS.Services;

public static class ReceiptPrintService
{
    public static (bool Success, string Message) PrintThermalReceipt(
        string orderCode,
        string customerName,
        string cashierName,
        string paymentMethod,
        decimal subTotal,
        decimal vatAmount,
        decimal discount,
        decimal grandTotal,
        decimal changeDue,
        List<CartItem> items,
        bool showDialogIfNoPrinter = false)
    {
        try
        {
            var settings = AppSettingsService.Current;
            double pageWidth = settings.PaperSize == "K57" ? 215 : 300;

            var doc = BuildReceiptFlowDocument(
                orderCode, customerName, cashierName, paymentMethod,
                subTotal, vatAmount, discount, grandTotal, changeDue, items, pageWidth);

            var printDialog = new PrintDialog();

            // Try to match configured printer
            try
            {
                var server = new LocalPrintServer();
                var queues = server.GetPrintQueues(new[] { EnumeratedPrintQueueTypes.Local, EnumeratedPrintQueueTypes.Connections });
                var matched = queues.FirstOrDefault(q =>
                    !string.IsNullOrWhiteSpace(settings.PrinterName) &&
                    (q.Name.Contains(settings.PrinterName.Split('(')[0].Trim(), StringComparison.OrdinalIgnoreCase) ||
                     settings.PrinterName.Contains(q.Name, StringComparison.OrdinalIgnoreCase)));

                if (matched != null)
                {
                    printDialog.PrintQueue = matched;
                }
            }
            catch { }

            if (printDialog.PrintQueue == null && !showDialogIfNoPrinter)
            {
                return (false, "Chưa tìm thấy máy in phù hợp trong hệ thống. Vui lòng chọn máy in hoặc dùng hộp thoại in.");
            }

            if (showDialogIfNoPrinter && printDialog.ShowDialog() != true)
            {
                return (false, "Người dùng đã hủy lệnh in.");
            }

            doc.PageWidth = pageWidth;
            doc.PagePadding = new Thickness(10);
            doc.ColumnWidth = pageWidth - 20;

            IDocumentPaginatorSource paginatorSource = doc;
            printDialog.PrintDocument(paginatorSource.DocumentPaginator, $"HoaDon_{orderCode}");
            return (true, $"Đã gửi lệnh in hóa đơn {orderCode} ({settings.PaperSize}) đến máy in '{printDialog.PrintQueue?.Name ?? "mặc định"}'.");
        }
        catch (Exception ex)
        {
            return (false, $"Lỗi in hóa đơn: {ex.Message}");
        }
    }

    public static (bool Success, string Message) PrintTestPage()
    {
        var sampleItems = new List<CartItem>
        {
            new() { ProductName = "Sữa tươi Vinamilk 1L (Test)", Quantity = 1, UnitPrice = 34000 },
            new() { ProductName = "Bánh Oreo Socola 133g (Test)", Quantity = 2, UnitPrice = 18000 }
        };
        return PrintThermalReceipt(
            "TEST-K80",
            "Khách Kiểm Tra",
            AuthService.CurrentUser.FullName,
            "Tiền mặt",
            70000,
            5600,
            0,
            75600,
            24400,
            sampleItems,
            showDialogIfNoPrinter: true);
    }

    public static (bool Success, string Message) PrintShiftZReport(ShiftSessionInfo shift)
    {
        try
        {
            var doc = new FlowDocument
            {
                FontFamily = new FontFamily("Consolas"),
                FontSize = 11,
                PageWidth = 300,
                PagePadding = new Thickness(12),
                ColumnWidth = 276
            };

            doc.Blocks.Add(new Paragraph(new Run("KATQ SUPERMARKET")) { FontWeight = FontWeights.Bold, FontSize = 14, TextAlignment = TextAlignment.Center, Margin = new Thickness(0, 0, 0, 2) });
            doc.Blocks.Add(new Paragraph(new Run("BÁO CÁO CHỐT CA (Z-REPORT)")) { FontWeight = FontWeights.Bold, FontSize = 12, TextAlignment = TextAlignment.Center, Margin = new Thickness(0, 0, 0, 8) });
            doc.Blocks.Add(new Paragraph(new Run("----------------------------------------")) { TextAlignment = TextAlignment.Center, Margin = new Thickness(0, 2, 0, 4) });

            void AddLine(string text, bool bold = false)
            {
                doc.Blocks.Add(new Paragraph(new Run(text))
                {
                    FontWeight = bold ? FontWeights.Bold : FontWeights.Normal,
                    Margin = new Thickness(0, 1, 0, 1)
                });
            }

            AddLine($"Mã ca: #{shift.SessionId} ({shift.ShiftName})", true);
            AddLine($"Thu ngân: {shift.EmployeeName}");
            AddLine($"Quầy POS: {shift.WorkstationName}");
            AddLine($"Mở ca: {shift.StartTime:dd/MM/yyyy HH:mm}");
            AddLine($"Chốt ca: {(shift.EndTime ?? DateTime.Now):dd/MM/yyyy HH:mm}");
            doc.Blocks.Add(new Paragraph(new Run("----------------------------------------")) { TextAlignment = TextAlignment.Center, Margin = new Thickness(0, 4, 0, 4) });
            AddLine($"Số đơn hàng: {shift.TotalOrdersCount}");
            AddLine($"Tiền đầu ca: {shift.InitialCash:N0} đ");
            AddLine($"Bán Tiền mặt: {shift.CashSalesAmount:N0} đ");
            AddLine($"Bán VietQR:   {shift.QrSalesAmount:N0} đ");
            AddLine($"Bán Thẻ POS:  {shift.CardSalesAmount:N0} đ");
            AddLine($"TỔNG DOANH THU: {shift.TotalRevenue:N0} đ", true);
            doc.Blocks.Add(new Paragraph(new Run("----------------------------------------")) { TextAlignment = TextAlignment.Center, Margin = new Thickness(0, 4, 0, 4) });
            AddLine($"Két dự kiến: {shift.ExpectedCash:N0} đ");
            AddLine($"Thực kiểm:   {shift.ActualCash:N0} đ", true);
            AddLine($"Chênh lệch:  {shift.DifferenceAmount:N0} đ", true);
            if (!string.IsNullOrWhiteSpace(shift.DiscrepancyReason))
                AddLine($"Lý do: {shift.DiscrepancyReason}");

            var printDialog = new PrintDialog();
            if (printDialog.ShowDialog() != true)
                return (false, "Người dùng đã hủy in báo cáo Z.");

            IDocumentPaginatorSource paginatorSource = doc;
            printDialog.PrintDocument(paginatorSource.DocumentPaginator, $"ZReport_Ca_{shift.SessionId}");
            return (true, $"Đã in báo cáo Z ca #{shift.SessionId} thành công.");
        }
        catch (Exception ex)
        {
            return (false, $"Lỗi in báo cáo Z: {ex.Message}");
        }
    }

    private static FlowDocument BuildReceiptFlowDocument(
        string orderCode,
        string customerName,
        string cashierName,
        string paymentMethod,
        decimal subTotal,
        decimal vatAmount,
        decimal discount,
        decimal grandTotal,
        decimal changeDue,
        List<CartItem> items,
        double pageWidth)
    {
        var doc = new FlowDocument
        {
            FontFamily = new FontFamily("Consolas"),
            FontSize = 10.5,
            PageWidth = pageWidth,
            PagePadding = new Thickness(10),
            ColumnWidth = pageWidth - 20
        };

        doc.Blocks.Add(new Paragraph(new Run("KATQ SUPERMARKET")) { FontWeight = FontWeights.Bold, FontSize = 13, TextAlignment = TextAlignment.Center, Margin = new Thickness(0, 0, 0, 2) });
        doc.Blocks.Add(new Paragraph(new Run("HÓA ĐƠN BÁN HÀNG")) { FontWeight = FontWeights.Bold, FontSize = 11.5, TextAlignment = TextAlignment.Center, Margin = new Thickness(0, 0, 0, 6) });
        doc.Blocks.Add(new Paragraph(new Run($"Mã đơn: {orderCode}")) { Margin = new Thickness(0, 1, 0, 1) });
        doc.Blocks.Add(new Paragraph(new Run($"Ngày: {DateTime.Now:dd/MM/yyyy HH:mm:ss}")) { Margin = new Thickness(0, 1, 0, 1) });
        doc.Blocks.Add(new Paragraph(new Run($"Thu ngân: {cashierName}")) { Margin = new Thickness(0, 1, 0, 1) });
        doc.Blocks.Add(new Paragraph(new Run($"Khách: {customerName}")) { Margin = new Thickness(0, 1, 0, 4) });
        doc.Blocks.Add(new Paragraph(new Run("------------------------------------")) { Margin = new Thickness(0, 2, 0, 2) });

        foreach (var item in items)
        {
            doc.Blocks.Add(new Paragraph(new Run($"{item.ProductName} x{item.Quantity} = {item.FormattedTotal}"))
            {
                Margin = new Thickness(0, 1, 0, 1)
            });
        }

        doc.Blocks.Add(new Paragraph(new Run("------------------------------------")) { Margin = new Thickness(0, 2, 0, 2) });
        doc.Blocks.Add(new Paragraph(new Run($"Tạm tính: {subTotal:N0} đ")) { Margin = new Thickness(0, 1, 0, 1) });
        doc.Blocks.Add(new Paragraph(new Run($"VAT (8%): {vatAmount:N0} đ")) { Margin = new Thickness(0, 1, 0, 1) });
        doc.Blocks.Add(new Paragraph(new Run($"Giảm giá: -{discount:N0} đ")) { Margin = new Thickness(0, 1, 0, 1) });
        doc.Blocks.Add(new Paragraph(new Run($"TỔNG CỘNG: {grandTotal:N0} đ")) { FontWeight = FontWeights.Bold, FontSize = 12, Margin = new Thickness(0, 2, 0, 2) });
        doc.Blocks.Add(new Paragraph(new Run($"Thanh toán: {paymentMethod}")) { Margin = new Thickness(0, 1, 0, 1) });
        if (changeDue > 0)
            doc.Blocks.Add(new Paragraph(new Run($"Tiền thối: {changeDue:N0} đ")) { Margin = new Thickness(0, 1, 0, 1) });
        doc.Blocks.Add(new Paragraph(new Run("Cảm ơn Quý Khách!")) { TextAlignment = TextAlignment.Center, Margin = new Thickness(0, 6, 0, 0) });

        return doc;
    }
}
