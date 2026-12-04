using System;
using System.Collections.Generic;

namespace SmartSupermarket.POS.Models;

public class ProductItem
{
    public int ProductId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public string Barcode { get; set; } = string.Empty;
    public string CategoryName { get; set; } = string.Empty;
    public int? CategoryId { get; set; }
    public decimal Price { get; set; }
    public decimal? CostPrice { get; set; }
    public string ImageUrl { get; set; } = string.Empty;
    public string Unit { get; set; } = "Cái";
    public int Stock { get; set; } = 10;
    public string Status { get; set; } = "Đang bán";
    public bool IsNearExpiry { get; set; }
    public bool IsExpired { get; set; }
    public string StockStatusLabel => Stock <= 0 ? "Hết hàng" : (Stock < 10 ? "Sắp hết" : "Đủ hàng");
    public string FormattedPrice => $"{Price:N0} đ";
    public string FormattedStock => $"Tồn: {Stock} {Unit}";
}

public class CartItem
{
    public int ProductId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public string Barcode { get; set; } = string.Empty;
    public int? CategoryId { get; set; }
    public decimal UnitPrice { get; set; }
    public int Quantity { get; set; } = 1;
    public decimal DiscountPercent { get; set; } = 0;
    public decimal TotalAmount => (UnitPrice * Quantity) * (1 - DiscountPercent / 100m);
    public string FormattedTotal => $"{TotalAmount:N0} đ";
    public string FormattedUnitPrice => $"{UnitPrice:N0} đ";
}

public class OrderItem
{
    public int OrderId { get; set; }
    public string OrderCode { get; set; } = string.Empty;
    public string DisplayOrderCode => string.IsNullOrWhiteSpace(OrderCode) ? $"ORD-{OrderId:D5}" : OrderCode;
    public string CustomerName { get; set; } = "Khách Lẻ";
    public string CustomerPhone { get; set; } = string.Empty;
    public string EmployeeName { get; set; } = "Thu Ngân";
    public decimal TotalAmount { get; set; }
    public decimal DiscountAmount { get; set; }
    public decimal FinalAmount { get; set; }
    public string PaymentMethod { get; set; } = "Tiền mặt";
    public int PaymentMethodCode { get; set; } = 1;
    public DateTime OrderDate { get; set; } = DateTime.Now;
    public string Status { get; set; } = "Hoàn thành";
    public string FormattedFinalAmount => $"{FinalAmount:N0} đ";
    public string FormattedTotal => FormattedFinalAmount;
    public string FormattedDate => OrderDate.ToString("dd/MM/yyyy HH:mm");
    public List<CartItem> Items { get; set; } = new();
}

public class CustomerItem
{
    public int CustomerId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string PhoneNumber { get; set; } = string.Empty;
    public int LoyaltyPoints { get; set; }
    public string Tier { get; set; } = "Thành viên mới";
}

public class ParkedOrder
{
    public string ParkId { get; set; } = $"TAM-{DateTime.Now:HHmmss}";
    public DateTime ParkedAt { get; set; } = DateTime.Now;
    public int? CustomerId { get; set; }
    public string CustomerName { get; set; } = "Khách Lẻ";
    public string CustomerPhone { get; set; } = string.Empty;
    public string CustomerTier { get; set; } = string.Empty;
    public int LoyaltyPoints { get; set; }
    public string AppliedPromoCode { get; set; } = string.Empty;
    public decimal DiscountAmount { get; set; }
    public int PaymentMethod { get; set; } = 1; // 1: Cash, 2: VietQR, 3: Card
    public List<CartItem> Items { get; set; } = new();

    public int TotalQuantity => Items.Sum(i => i.Quantity);
    public decimal SubTotal => Items.Sum(i => i.TotalAmount);
    public decimal FinalAmount => Math.Max(0, SubTotal + Math.Round(SubTotal * 0.08m, 0) - DiscountAmount);
    public string FormattedParkedAt => ParkedAt.ToString("HH:mm:ss dd/MM");
    public string FormattedFinalAmount => $"{FinalAmount:N0} đ";
}

public class PromotionItem
{
    public int PromotionId { get; set; }
    public string PromotionCode { get; set; } = string.Empty;
    public string PromotionName { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string DiscountType { get; set; } = "Percentage";
    public decimal DiscountValue { get; set; }
    public decimal MinimumOrderAmount { get; set; }
    public decimal? MaximumDiscountAmount { get; set; }
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    public bool IsActive { get; set; }

    public string DiscountDisplay => DiscountType.Equals("Percentage", StringComparison.OrdinalIgnoreCase)
        ? $"Giảm {DiscountValue:0.#}%" + (MaximumDiscountAmount.HasValue ? $" (tối đa {MaximumDiscountAmount.Value:N0} đ)" : "")
        : $"Giảm {DiscountValue:N0} đ";

    public string ConditionDisplay => MinimumOrderAmount > 0
        ? $"Đơn tối thiểu {MinimumOrderAmount:N0} đ"
        : "Áp dụng mọi đơn hàng";
}

public class ApplyPromotionResult
{
    public bool IsSuccess { get; set; }
    public string Message { get; set; } = string.Empty;
    public string PromotionCode { get; set; } = string.Empty;
    public string PromotionName { get; set; } = string.Empty;
    public decimal DiscountAmount { get; set; }
    public decimal FinalAmount { get; set; }
}

public class ShiftSessionInfo
{
    public int SessionId { get; set; }
    public string ShiftName { get; set; } = string.Empty;
    public int EmployeeId { get; set; }
    public string EmployeeName { get; set; } = string.Empty;
    public string WorkstationName { get; set; } = "POS-01";
    public DateTime StartTime { get; set; }
    public DateTime? EndTime { get; set; }
    public decimal InitialCash { get; set; }
    public int TotalOrdersCount { get; set; }
    public decimal CashSalesAmount { get; set; }
    public decimal QrSalesAmount { get; set; }
    public decimal CardSalesAmount { get; set; }
    public decimal TotalRevenue { get; set; }
    public decimal ExpectedCash { get; set; }
    public decimal ActualCash { get; set; }
    public decimal DifferenceAmount { get; set; }
    public string? DiscrepancyReason { get; set; }
    public string Status { get; set; } = "Open";
}

public class ShiftOrderRow
{
    public int OrderId { get; set; }
    public string OrderCode { get; set; } = string.Empty;
    public DateTime OrderDate { get; set; }
    public string CustomerName { get; set; } = "Khách Lẻ";
    public string PaymentMethodName { get; set; } = "Tiền mặt";
    public decimal FinalAmount { get; set; }
    public string Status { get; set; } = "Completed";
    public string FormattedDate => OrderDate.ToString("HH:mm:ss dd/MM");
    public string FormattedFinalAmount => $"{FinalAmount:N0} đ";
}

public class InventoryBatchItem
{
    public int BatchId { get; set; }
    public string BatchCode { get; set; } = string.Empty;
    public string ProductName { get; set; } = string.Empty;
    public string Quantity { get; set; } = string.Empty;
    public string ExpiryDate { get; set; } = string.Empty;
    public string Location { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
}

public class ImportScanItem : System.ComponentModel.INotifyPropertyChanged
{
    public int ProductId { get; set; }
    public string Barcode { get; set; } = string.Empty;
    public string ProductName { get; set; } = string.Empty;
    public string Unit { get; set; } = "Cái";
    public int ExpectedQty { get; set; }
    private int _scannedQty;
    private decimal _costPrice;

    public event System.ComponentModel.PropertyChangedEventHandler? PropertyChanged;

    public int ScannedQty
    {
        get => _scannedQty;
        set
        {
            if (_scannedQty == value) return;
            _scannedQty = value;
            PropertyChanged?.Invoke(this, new(nameof(ScannedQty)));
            PropertyChanged?.Invoke(this, new(nameof(FormattedLineTotal)));
        }
    }

    public decimal CostPrice
    {
        get => _costPrice;
        set
        {
            if (_costPrice == value) return;
            _costPrice = value;
            PropertyChanged?.Invoke(this, new(nameof(CostPrice)));
            PropertyChanged?.Invoke(this, new(nameof(FormattedLineTotal)));
        }
    }
    public DateTime? ExpiryDate { get; set; }
    public string Status => ScannedQty == ExpectedQty && ExpectedQty > 0
        ? "Đủ số lượng"
        : (ScannedQty > ExpectedQty && ExpectedQty > 0 ? "Dư hàng" : (ExpectedQty > 0 ? "Thiếu hàng" : "Đã quét"));
    public string FormattedCostPrice => $"{CostPrice:N0} đ";
    public decimal LineTotal => CostPrice * ScannedQty;
    public string FormattedLineTotal => $"{LineTotal:N0} đ";
}

public class ImportReceiptSummary
{
    public int ImportReceiptId { get; set; }
    public string ReceiptCode { get; set; } = string.Empty;
    public string SupplierName { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}

public class StockAuditSummary
{
    public Guid AuditId { get; set; }
    public string AuditCode { get; set; } = string.Empty;
    public string Zone { get; set; } = string.Empty;
    public string Status { get; set; } = "Draft";
    public string CreatedBy { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public int TotalItems { get; set; }
    public int DiffItems { get; set; }
    public string FormattedDate => CreatedAt.ToLocalTime().ToString("dd/MM/yyyy HH:mm");
}

public class StockAuditDetailRow
{
    public int ProductId { get; set; }
    public string Barcode { get; set; } = string.Empty;
    public string ProductName { get; set; } = string.Empty;
    public int SystemQty { get; set; }
    public int ActualQty { get; set; }
    public int Variance => ActualQty - SystemQty;
    public decimal UnitPrice { get; set; }
    public decimal LossValue => Variance * UnitPrice;
    public string LossReason { get; set; } = string.Empty;
    public string Notes { get; set; } = string.Empty;
    public string FormattedVariance => Variance > 0 ? $"+{Variance}" : Variance.ToString();
    public string FormattedLossValue => $"{LossValue:N0} đ";
}

public class StaffNotificationItem
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string Title { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public string TimeText { get; set; } = DateTime.Now.ToString("HH:mm");
    public string Severity { get; set; } = "Info"; // Info, Warning, Danger
    public bool IsRead { get; set; }
}

public class PosSettingsModel
{
    public string Theme { get; set; } = "Light"; // Light | Dark
    public string PrinterName { get; set; } = "EPSON TM-T82X (USB / LAN)";
    public string PaperSize { get; set; } = "K80"; // K80 | K57
    public bool BeepOnScan { get; set; } = true;
    public bool AutoOpenDrawer { get; set; } = true;
    public bool AutoPrintReceipt { get; set; } = true;
    public string ApiBaseUrl { get; set; } = "http://localhost:5137";
    public string VietQrBankBin { get; set; } = "";
    public string VietQrAccountNo { get; set; } = "";
    public string VietQrAccountName { get; set; } = "";
}

public sealed record SupplierOption(int SupplierId, string SupplierName);

public class CategoryTreeItem
{
    public int CategoryId { get; set; }
    public string CategoryName { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int? ParentId { get; set; }
    public int ProductCount { get; set; }
    public bool IsActive { get; set; } = true;
    public List<CategoryTreeItem> Children { get; set; } = new();
}

public class SupplierItem
{
    public int SupplierId { get; set; }
    public string SupplierName { get; set; } = string.Empty;
    public string ContactName { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;
    public byte Status { get; set; } = 1;
    public string? TaxCode { get; set; }
    public bool IsActive => Status == 1;
    public int ProductCount { get; set; }
    public string StatusLabel => IsActive ? "Đang hợp tác" : "Ngưng hợp tác";
}

public class AdminEmployeeItem
{
    public int EmployeeId { get; set; }
    public string EmployeeCode { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string Role { get; set; } = "Staff";
    public string ShiftName { get; set; } = string.Empty;
    public string Department { get; set; } = string.Empty;
    public string Status { get; set; } = "Active";
    public bool IsOnline { get; set; }
    public string CurrentMachine { get; set; } = "N/A";
    public string OnlineLabel => IsOnline ? "Online" : "Offline";
}

public class AdminUserAccountItem
{
    public int UserId { get; set; }
    public string Username { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string PhoneNumber { get; set; } = string.Empty;
    public string Role { get; set; } = "Staff";
    public string Status { get; set; } = "Active";
    public int? BranchId { get; set; }
}

public class OnlineWorkstationItem
{
    public int UserId { get; set; }
    public string Username { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
    public string WorkstationName { get; set; } = string.Empty;
    public bool IsOnline { get; set; }
    public int? ActiveSessionId { get; set; }
    public string ActiveShiftName { get; set; } = string.Empty;
    public decimal CurrentSessionRevenue { get; set; }
    public int CurrentSessionOrdersCount { get; set; }
    public string OnlineLabel => IsOnline ? "Đang Online" : "Offline";
    public string FormattedRevenue => $"{CurrentSessionRevenue:N0} đ";
}

public class AttendanceItem
{
    public string EmployeeCode { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string ShiftName { get; set; } = string.Empty;
    public string CheckIn { get; set; } = string.Empty;
    public string CheckOut { get; set; } = string.Empty;
    public string WorkingHours { get; set; } = string.Empty;
    public int LateMinute { get; set; }
    public string Status { get; set; } = string.Empty;
}

public class DiscountRuleItem
{
    public int RuleId { get; set; }
    public string RuleName { get; set; } = string.Empty;
    public int DaysBeforeExpiry { get; set; }
    public decimal DiscountPercent { get; set; }
    public bool IsActive { get; set; } = true;
    public string FormattedDiscount => $"Giảm {DiscountPercent:0.#}%";
    public string FormattedCondition => $"Còn ≤ {DaysBeforeExpiry} ngày";
}

public class ExpiringProductItem
{
    public int ProductId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public string Barcode { get; set; } = string.Empty;
    public int DaysRemaining { get; set; }
    public decimal OriginalPrice { get; set; }
    public decimal SuggestedDiscountPercent { get; set; }
    public decimal DiscountedPrice { get; set; }
    public string FormattedOriginalPrice => $"{OriginalPrice:N0} đ";
    public string FormattedDiscountedPrice => $"{DiscountedPrice:N0} đ";
    public string FormattedDays => $"{DaysRemaining} ngày";
}

public class RevenueProfitSummary
{
    public int TotalOrders { get; set; }
    public decimal TotalRevenue { get; set; }
    public decimal TotalCost { get; set; }
    public decimal TotalLoss { get; set; }
    public decimal GrossProfit { get; set; }
    public decimal ProfitMargin { get; set; }
    public decimal AvgOrderValue { get; set; }
    public decimal CashSales { get; set; }
    public decimal QrSales { get; set; }
    public decimal CardSales { get; set; }
}

public class BestSellerReportItem
{
    public int Rank { get; set; }
    public string Barcode { get; set; } = string.Empty;
    public string ProductName { get; set; } = string.Empty;
    public string CategoryName { get; set; } = string.Empty;
    public int TotalQuantity { get; set; }
    public decimal TotalRevenue { get; set; }
    public string FormattedRevenue => $"{TotalRevenue:N0} đ";
}
