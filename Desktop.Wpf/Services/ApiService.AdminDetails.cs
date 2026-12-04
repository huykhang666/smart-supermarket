using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;

namespace SmartSupermarket.POS.Services;

public partial class ApiService
{
    private static readonly JsonSerializerOptions AdminReadOptions = new(JsonSerializerDefaults.Web);
    private static string ReportBranchFilter => AuthService.CurrentUser.BranchId is int branch ? $"&branchId={branch}" : "";

    private async Task<(T? Data, string Error)> ReadAdminDataAsync<T>(string path) where T : class
    {
        try
        {
            using var request = CreateRequest(HttpMethod.Get, BaseUrl + path);
            using var response = await _httpClient.SendAsync(request);
            var body = await response.Content.ReadAsStringAsync();
            if (!response.IsSuccessStatusCode)
                return (null, ExtractErrorMessage(body, (int)response.StatusCode));

            using var document = JsonDocument.Parse(body);
            var data = document.RootElement.GetProperty("data").Deserialize<T>(AdminReadOptions);
            return data is null ? (null, "Máy chủ không trả về dữ liệu hợp lệ.") : (data, "");
        }
        catch (Exception ex)
        {
            return (null, $"Không tải được dữ liệu: {ex.Message}");
        }
    }

    internal Task<(List<SupplierProductRow>? Data, string Error)> GetSupplierProductsAsync(int id)
        => ReadAdminDataAsync<List<SupplierProductRow>>($"/api/v1/suppliers/{id}/products");

    internal Task<(AdminItems<CustomerPointRow>? Data, string Error)> GetCustomerPointsAsync(int id)
        => ReadAdminDataAsync<AdminItems<CustomerPointRow>>($"/api/v1/customers/{id}/loyalty/history");

    internal Task<(AdminItems<CustomerOrderRow>? Data, string Error)> GetCustomerOrdersAsync(int id)
        => ReadAdminDataAsync<AdminItems<CustomerOrderRow>>($"/api/v1/customers/{id}/orders?page=1&pageSize=50");

    internal Task<(ImportDetails? Data, string Error)> GetImportDetailsAsync(int id)
        => ReadAdminDataAsync<ImportDetails>($"/api/import-receipts/{id}");

    internal Task<(InventoryExpiryData? Data, string Error)> GetInventoryExpiryReportAsync()
        => ReadAdminDataAsync<InventoryExpiryData>($"/api/v1/reports/inventory-expiry?daysThreshold=5{ReportBranchFilter}");

    internal Task<(CashierReportData? Data, string Error)> GetCashierReportAsync(DateTime date)
        => ReadAdminDataAsync<CashierReportData>($"/api/v1/reports/cashier-shift?date={date:yyyy-MM-dd}{ReportBranchFilter}");

    internal Task<(bool Success, string Message)> ChangeDraftReceiptAsync(int id, bool confirm)
        => WriteDraftReceiptAsync(id, confirm ? HttpMethod.Post : HttpMethod.Delete, confirm ? "/confirm" : "");

    private async Task<(bool Success, string Message)> WriteDraftReceiptAsync(int id, HttpMethod method, string suffix)
    {
        try
        {
            using var req = CreateRequest(method, $"{BaseUrl}/api/import-receipts/{id}{suffix}");
            using var response = await _httpClient.SendAsync(req);
            var body = await response.Content.ReadAsStringAsync();
            return response.IsSuccessStatusCode ? (true, "") : (false, ExtractErrorMessage(body, (int)response.StatusCode));
        }
        catch (Exception ex)
        {
            return (false, ex.Message);
        }
    }
}

internal sealed record AdminItems<T>(List<T> Items);
internal sealed record SupplierProductRow(string ProductName, string Barcode, decimal PurchasePrice, int LeadTime, int MinimumOrderQuantity);
internal sealed record CustomerPointRow(DateTime CreatedAt, int? OrderId, int PointChange);
internal sealed record CustomerOrderRow(int OrderId, DateTime OrderDate, decimal TotalAmount, decimal DiscountAmount, decimal FinalAmount);
internal sealed record ImportDetails([property: System.Text.Json.Serialization.JsonPropertyName("importDetails")] List<ImportDetailRow> ImportDetailsItems);
internal sealed record ImportDetailRow(int ProductId, ImportProduct? Product, int Quantity, decimal CostPrice, DateOnly? ExpiryDate, decimal SubTotal)
{
    public string ProductName => Product?.ProductName ?? $"#{ProductId}";
}
internal sealed record ImportProduct(string ProductName);
internal sealed record InventoryExpiryData(List<ExpiryReportRow> ExpiringBatches, List<SlowMovingReportRow> SlowMovingItems);
internal sealed record ExpiryReportRow(string BatchCode, string ProductName, int Quantity, DateTime ExpiryDate, string Status);
internal sealed record SlowMovingReportRow(string Barcode, string ProductName, int QuantityOnHand, int SoldLast30Days, decimal InventoryValue);
internal sealed record CashierReportData(List<CashierReportRow> Cashiers, List<CashierShiftRow> Shifts);
internal sealed record CashierReportRow(string FullName, int TotalOrders, decimal TotalRevenue, decimal CashAmount, decimal QrAmount, decimal CardAmount);
internal sealed record CashierShiftRow(string ShiftName, string TimeRange, int TotalOrders, decimal TotalRevenue, decimal CashAmount, decimal NonCashAmount);
