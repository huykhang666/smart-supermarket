using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;

namespace Desktop.Services;

internal static class ProductPageLoader
{
    public static async Task<List<JsonElement>> GetAllAsync(HttpClient client, string apiBaseUrl, string? search = null)
    {
        const int pageSize = 100;
        var products = new List<JsonElement>();
        string searchQuery = string.IsNullOrWhiteSpace(search) ? "" : $"&search={Uri.EscapeDataString(search)}";

        for (int page = 1; ; page++)
        {
            using var response = await client.GetAsync($"{apiBaseUrl.TrimEnd('/')}/api/products?page={page}&pageSize={pageSize}{searchQuery}");
            response.EnsureSuccessStatusCode();
            using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
            var root = doc.RootElement;
            var data = root.ValueKind == JsonValueKind.Object && root.TryGetProperty("data", out var value) ? value : root;
            var items = data.ValueKind == JsonValueKind.Object && data.TryGetProperty("items", out var list) ? list : data;
            if (items.ValueKind != JsonValueKind.Array)
                throw new JsonException("Danh sách sản phẩm không đúng định dạng.");

            int count = items.GetArrayLength();
            foreach (var item in items.EnumerateArray()) products.Add(item.Clone());

            if (data.ValueKind == JsonValueKind.Object && data.TryGetProperty("totalCount", out var total) && total.TryGetInt32(out int totalCount))
            {
                if (products.Count >= totalCount || count == 0) break;
            }
            else if (count < pageSize) break;
        }

        return products;
    }
}
