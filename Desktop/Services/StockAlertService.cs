using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Threading.Tasks;

namespace Desktop.Services;

internal sealed record StockAlert(int ProductId, string Name, string Unit, int Quantity, int Minimum)
{
    public bool IsOutOfStock => Quantity <= 0;
    // The inventory screen warns at or below the minimum.
    public int SuggestedImport => Math.Max(0, Minimum + 1 - Quantity);
}

internal static class StockAlertService
{
    public static async Task<List<StockAlert>> LoadAsync(HttpClient client)
        => (await LoadInventoryAsync(client)).FindAll(a => a.IsOutOfStock || a.Quantity <= a.Minimum);

    public static async Task<List<StockAlert>> LoadInventoryAsync(HttpClient client)
    {
        const int pageSize = 100;
        var alerts = new List<StockAlert>();
        int received = 0;
        for (int page = 1; ; page++)
        {
            using var request = new HttpRequestMessage(HttpMethod.Get,
                $"{AppTheme.ApiBaseUrl}/api/inventory?branchId={CurrentSession.BranchId}&page={page}&pageSize={pageSize}");
            if (!string.IsNullOrWhiteSpace(CurrentSession.Token))
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", CurrentSession.Token);
            using var response = await client.SendAsync(request);
            response.EnsureSuccessStatusCode();
            using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
            var root = doc.RootElement;
            var data = root.TryGetProperty("data", out var d) ? d : root;
            if (!data.TryGetProperty("items", out var items) && !data.TryGetProperty("Items", out items))
                throw new JsonException("Không đọc được danh sách tồn kho.");
            if (items.ValueKind != JsonValueKind.Array) throw new JsonException();
            foreach (var item in items.EnumerateArray())
            {
                received++;
                int qty = item.TryGetProperty("quantityOnHand", out var q) && q.TryGetInt32(out int n) ? n : 0;
                int min = item.TryGetProperty("minStockLevel", out var m) && m.TryGetInt32(out int v) ? v : 10;
                int id = item.TryGetProperty("productId", out var p) && p.TryGetInt32(out int i) ? i : 0;
                var product = item.TryGetProperty("product", out var prod) ? prod : default;
                string name = product.ValueKind == JsonValueKind.Object && product.TryGetProperty("productName", out var nm)
                    ? nm.GetString() ?? $"Sản phẩm #{id}" : $"Sản phẩm #{id}";
                string unit = product.ValueKind == JsonValueKind.Object && product.TryGetProperty("unit", out var un)
                    ? un.GetString() ?? "đơn vị" : "đơn vị";
                alerts.Add(new StockAlert(id, name, unit, qty, min));
            }
            int total = data.TryGetProperty("totalCount", out var t) && t.TryGetInt32(out int count)
                ? count : data.TryGetProperty("TotalCount", out t) && t.TryGetInt32(out count) ? count : received;
            if (items.GetArrayLength() == 0 || received >= total) break;
        }
        return alerts;
    }
}
