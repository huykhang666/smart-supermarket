using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;
using SmartSupermarket.POS.Models;

namespace SmartSupermarket.POS.Services;

public partial class ApiService
{
    #region Admin Products

    public async Task<(bool Success, string Message, ProductItem? Product)> CreateProductAsync(
        string name, string? barcode, int categoryId, int? supplierId, decimal price, decimal? costPrice, string unit)
    {
        try
        {
            var payload = new
            {
                productName = name,
                barcode = string.IsNullOrWhiteSpace(barcode) ? null : barcode.Trim(),
                categoryId = categoryId,
                supplierId = supplierId,
                price = price,
                costPrice = costPrice,
                unit = string.IsNullOrWhiteSpace(unit) ? "Cái" : unit.Trim()
            };
            using var req = CreateRequest(HttpMethod.Post, $"{BaseUrl}/api/products", payload);
            var res = await _httpClient.SendAsync(req);
            var body = await res.Content.ReadAsStringAsync();
            if (!res.IsSuccessStatusCode)
                return (false, ExtractErrorMessage(body, (int)res.StatusCode), null);

            using var doc = JsonDocument.Parse(body);
            var p = doc.RootElement.TryGetProperty("data", out var data) ? ParseProductItem(data) : null;
            return (true, "Đã thêm sản phẩm mới thành công!", p);
        }
        catch (Exception ex)
        {
            return (false, $"Lỗi thêm sản phẩm: {ex.Message}", null);
        }
    }

    public async Task<(bool Success, string Message)> UpdateProductAsync(
        int productId, string name, string barcode, int categoryId, int? supplierId, decimal price, decimal? costPrice, string unit)
    {
        try
        {
            var payload = new
            {
                productName = name,
                barcode = barcode,
                categoryId = categoryId,
                supplierId = supplierId,
                price = price,
                costPrice = costPrice,
                unit = string.IsNullOrWhiteSpace(unit) ? "Cái" : unit.Trim()
            };
            using var req = CreateRequest(HttpMethod.Put, $"{BaseUrl}/api/products/{productId}", payload);
            var res = await _httpClient.SendAsync(req);
            var body = await res.Content.ReadAsStringAsync();
            if (!res.IsSuccessStatusCode)
                return (false, ExtractErrorMessage(body, (int)res.StatusCode));

            return (true, "Đã cập nhật sản phẩm thành công!");
        }
        catch (Exception ex)
        {
            return (false, $"Lỗi cập nhật sản phẩm: {ex.Message}");
        }
    }

    public async Task<(bool Success, string Message)> DeleteProductAsync(int productId)
    {
        try
        {
            using var req = CreateRequest(HttpMethod.Delete, $"{BaseUrl}/api/products/{productId}");
            var res = await _httpClient.SendAsync(req);
            var body = await res.Content.ReadAsStringAsync();
            if (!res.IsSuccessStatusCode)
                return (false, ExtractErrorMessage(body, (int)res.StatusCode));

            return (true, "Đã xóa sản phẩm thành công!");
        }
        catch (Exception ex)
        {
            return (false, $"Lỗi xóa sản phẩm: {ex.Message}");
        }
    }

    public async Task<string?> GenerateBarcodeAsync()
    {
        try
        {
            using var req = CreateRequest(HttpMethod.Post, $"{BaseUrl}/api/products/generate-barcode");
            var res = await _httpClient.SendAsync(req);
            if (!res.IsSuccessStatusCode) return null;
            var body = await res.Content.ReadAsStringAsync();
            using var doc = JsonDocument.Parse(body);
            if (doc.RootElement.TryGetProperty("data", out var data) && data.ValueKind == JsonValueKind.String)
                return data.GetString();
        }
        catch { }
        return null;
    }

    #endregion

    #region Categories

    public async Task<(bool Success, string Message, List<CategoryTreeItem> Tree)> GetCategoryTreeAsync()
    {
        var list = new List<CategoryTreeItem>();
        try
        {
            using var req = CreateRequest(HttpMethod.Get, $"{BaseUrl}/api/v1/categories/tree");
            var res = await _httpClient.SendAsync(req);
            var body = await res.Content.ReadAsStringAsync();
            if (!res.IsSuccessStatusCode)
                return (false, ExtractErrorMessage(body, (int)res.StatusCode), list);

            using var doc = JsonDocument.Parse(body);
            if (doc.RootElement.TryGetProperty("data", out var data) && data.ValueKind == JsonValueKind.Array)
            {
                foreach (var el in data.EnumerateArray())
                    list.Add(ParseCategoryNode(el));
            }
            return (true, "OK", list);
        }
        catch (Exception ex)
        {
            return (false, $"Lỗi tải cây danh mục: {ex.Message}", list);
        }
    }

    private static CategoryTreeItem ParseCategoryNode(JsonElement el)
    {
        var node = new CategoryTreeItem
        {
            CategoryId = el.TryGetProperty("categoryId", out var id) ? id.GetInt32() : 0,
            CategoryName = el.TryGetProperty("categoryName", out var cn) ? cn.GetString() ?? "" : "",
            Slug = el.TryGetProperty("slug", out var sl) ? sl.GetString() ?? "" : "",
            Description = el.TryGetProperty("description", out var ds) && ds.ValueKind == JsonValueKind.String ? ds.GetString() : null,
            ParentId = el.TryGetProperty("parentId", out var pid) && pid.ValueKind == JsonValueKind.Number ? pid.GetInt32() : null,
            ProductCount = el.TryGetProperty("productCount", out var pc) ? pc.GetInt32() : 0,
            IsActive = !el.TryGetProperty("isActive", out var ia) || ia.GetBoolean()
        };
        if (el.TryGetProperty("children", out var ch) && ch.ValueKind == JsonValueKind.Array)
        {
            foreach (var c in ch.EnumerateArray())
                node.Children.Add(ParseCategoryNode(c));
        }
        return node;
    }

    public async Task<(bool Success, string Message)> CreateCategoryAsync(string name, int? parentId, string? description)
    {
        try
        {
            using var req = CreateRequest(HttpMethod.Post, $"{BaseUrl}/api/v1/categories", new
            {
                categoryName = name.Trim(),
                parentId = parentId,
                description = description
            });
            var res = await _httpClient.SendAsync(req);
            var body = await res.Content.ReadAsStringAsync();
            if (!res.IsSuccessStatusCode)
                return (false, ExtractErrorMessage(body, (int)res.StatusCode));
            return (true, "Đã thêm danh mục mới thành công!");
        }
        catch (Exception ex)
        {
            return (false, $"Lỗi thêm danh mục: {ex.Message}");
        }
    }

    public async Task<(bool Success, string Message)> UpdateCategoryAsync(int id, string name, int? parentId, string? description)
    {
        try
        {
            using var req = CreateRequest(HttpMethod.Put, $"{BaseUrl}/api/v1/categories/{id}", new
            {
                categoryName = name.Trim(),
                parentId = parentId,
                description = description
            });
            var res = await _httpClient.SendAsync(req);
            var body = await res.Content.ReadAsStringAsync();
            if (!res.IsSuccessStatusCode)
                return (false, ExtractErrorMessage(body, (int)res.StatusCode));
            return (true, "Đã cập nhật danh mục thành công!");
        }
        catch (Exception ex)
        {
            return (false, $"Lỗi cập nhật danh mục: {ex.Message}");
        }
    }

    public async Task<(bool Success, string Message)> DeleteCategoryAsync(int id)
    {
        try
        {
            using var req = CreateRequest(HttpMethod.Delete, $"{BaseUrl}/api/v1/categories/{id}");
            var res = await _httpClient.SendAsync(req);
            var body = await res.Content.ReadAsStringAsync();
            if (!res.IsSuccessStatusCode)
                return (false, ExtractErrorMessage(body, (int)res.StatusCode));
            return (true, "Đã xóa danh mục thành công!");
        }
        catch (Exception ex)
        {
            return (false, $"Lỗi xóa danh mục: {ex.Message}");
        }
    }

    #endregion

    #region Suppliers

    public async Task<(bool Success, string Message, List<SupplierItem> Items)> GetAdminSuppliersAsync(string? search = null)
    {
        var list = new List<SupplierItem>();
        try
        {
            string url = string.IsNullOrWhiteSpace(search)
                ? $"{BaseUrl}/api/v1/suppliers?page=1&pageSize=100"
                : $"{BaseUrl}/api/v1/suppliers/search?keyword={Uri.EscapeDataString(search.Trim())}";

            using var req = CreateRequest(HttpMethod.Get, url);
            var res = await _httpClient.SendAsync(req);
            var body = await res.Content.ReadAsStringAsync();
            if (!res.IsSuccessStatusCode)
                return (false, ExtractErrorMessage(body, (int)res.StatusCode), list);

            using var doc = JsonDocument.Parse(body);
            if (doc.RootElement.TryGetProperty("data", out var data))
            {
                var arr = data.ValueKind == JsonValueKind.Array ? data
                        : (data.TryGetProperty("items", out var it) && it.ValueKind == JsonValueKind.Array ? it : default);
                if (arr.ValueKind == JsonValueKind.Array)
                {
                    foreach (var el in arr.EnumerateArray())
                    {
                        list.Add(new SupplierItem
                        {
                            SupplierId = el.TryGetProperty("supplierId", out var si) ? si.GetInt32() : 0,
                            SupplierName = el.TryGetProperty("supplierName", out var sn) ? sn.GetString() ?? "" : "",
                            ContactName = el.TryGetProperty("contactPerson", out var cn) ? cn.GetString() ?? "" : "",
                            Phone = el.TryGetProperty("phoneNumber", out var ph) ? ph.GetString() ?? "" : "",
                            Email = el.TryGetProperty("email", out var em) ? em.GetString() ?? "" : "",
                            Address = el.TryGetProperty("address", out var ad) ? ad.GetString() ?? "" : "",
                            Status = el.TryGetProperty("status", out var st) ? st.GetByte() : (byte)1,
                            TaxCode = el.TryGetProperty("taxCode", out var tax) ? tax.GetString() : null,
                            ProductCount = el.TryGetProperty("productCount", out var pc) ? pc.GetInt32() : 0
                        });
                    }
                }
            }
            return (true, "OK", list);
        }
        catch (Exception ex)
        {
            return (false, $"Lỗi tải nhà cung cấp: {ex.Message}", list);
        }
    }

    public async Task<(bool Success, string Message)> CreateSupplierAsync(string name, string contact, string phone, string email, string address)
    {
        try
        {
            using var req = CreateRequest(HttpMethod.Post, $"{BaseUrl}/api/v1/suppliers", new
            {
                supplierName = name.Trim(),
                contactPerson = contact.Trim(),
                phoneNumber = phone.Trim(),
                email = email.Trim(),
                address = address.Trim()
            });
            var res = await _httpClient.SendAsync(req);
            var body = await res.Content.ReadAsStringAsync();
            if (!res.IsSuccessStatusCode)
                return (false, ExtractErrorMessage(body, (int)res.StatusCode));
            return (true, "Đã thêm nhà cung cấp mới!");
        }
        catch (Exception ex)
        {
            return (false, $"Lỗi thêm nhà cung cấp: {ex.Message}");
        }
    }

    public async Task<(bool Success, string Message)> UpdateSupplierAsync(SupplierItem supplier, string name, string contact, string phone, string email, string address)
    {
        try
        {
            using var req = CreateRequest(HttpMethod.Put, $"{BaseUrl}/api/v1/suppliers/{supplier.SupplierId}", new
            {
                supplierName = name.Trim(),
                contactPerson = contact.Trim(),
                phoneNumber = phone.Trim(),
                email = email.Trim(),
                address = address.Trim(),
                status = supplier.Status,
                taxCode = supplier.TaxCode
            });
            var res = await _httpClient.SendAsync(req);
            var body = await res.Content.ReadAsStringAsync();
            if (!res.IsSuccessStatusCode)
                return (false, ExtractErrorMessage(body, (int)res.StatusCode));
            return (true, "Đã cập nhật nhà cung cấp!");
        }
        catch (Exception ex)
        {
            return (false, $"Lỗi cập nhật nhà cung cấp: {ex.Message}");
        }
    }

    public async Task<(bool Success, string Message)> DeleteSupplierAsync(int id)
    {
        try
        {
            using var req = CreateRequest(HttpMethod.Delete, $"{BaseUrl}/api/v1/suppliers/{id}");
            var res = await _httpClient.SendAsync(req);
            var body = await res.Content.ReadAsStringAsync();
            if (!res.IsSuccessStatusCode)
                return (false, ExtractErrorMessage(body, (int)res.StatusCode));
            return (true, "Đã xóa / ngưng hợp tác nhà cung cấp!");
        }
        catch (Exception ex)
        {
            return (false, $"Lỗi xóa nhà cung cấp: {ex.Message}");
        }
    }

    #endregion

    #region Customers

    public async Task<(bool Success, string Message, List<CustomerItem> Items)> GetCustomersAsync(string? search = null)
    {
        var list = new List<CustomerItem>();
        try
        {
            string url = string.IsNullOrWhiteSpace(search)
                ? $"{BaseUrl}/api/v1/customers?page=1&pageSize=100"
                : $"{BaseUrl}/api/v1/customers?page=1&pageSize=100&search={Uri.EscapeDataString(search.Trim())}";

            using var req = CreateRequest(HttpMethod.Get, url);
            var res = await _httpClient.SendAsync(req);
            var body = await res.Content.ReadAsStringAsync();
            if (!res.IsSuccessStatusCode)
                return (false, ExtractErrorMessage(body, (int)res.StatusCode), list);

            using var doc = JsonDocument.Parse(body);
            if (doc.RootElement.TryGetProperty("data", out var data))
            {
                var arr = data.ValueKind == JsonValueKind.Array ? data
                        : (data.TryGetProperty("items", out var it) && it.ValueKind == JsonValueKind.Array ? it : default);
                if (arr.ValueKind == JsonValueKind.Array)
                {
                    foreach (var el in arr.EnumerateArray())
                    {
                        list.Add(new CustomerItem
                        {
                            CustomerId = el.TryGetProperty("customerId", out var cid) ? cid.GetInt32() : 0,
                            FullName = el.TryGetProperty("fullName", out var fn) ? fn.GetString() ?? "" : "",
                            PhoneNumber = el.TryGetProperty("phone", out var pn) ? pn.GetString() ?? "" : "",
                            LoyaltyPoints = el.TryGetProperty("points", out var pt) ? pt.GetInt32() : (el.TryGetProperty("loyaltyPoints", out var lp) ? lp.GetInt32() : 0),
                            Tier = el.TryGetProperty("membershipLevel", out var ml) ? ml.GetString() ?? "Thành viên" : "Thành viên"
                        });
                    }
                }
            }
            return (true, "OK", list);
        }
        catch (Exception ex)
        {
            return (false, $"Lỗi tải danh sách khách hàng: {ex.Message}", list);
        }
    }

    public async Task<(bool Success, string Message)> CreateCustomerAsync(string fullName, string phoneNumber)
    {
        try
        {
            using var req = CreateRequest(HttpMethod.Post, $"{BaseUrl}/api/v1/customers", new
            {
                fullName = fullName.Trim(),
                phone = phoneNumber.Trim()
            });
            var res = await _httpClient.SendAsync(req);
            var body = await res.Content.ReadAsStringAsync();
            if (!res.IsSuccessStatusCode)
                return (false, ExtractErrorMessage(body, (int)res.StatusCode));
            return (true, "Đã thêm khách hàng Loyalty thành công!");
        }
        catch (Exception ex)
        {
            return (false, $"Lỗi thêm khách hàng: {ex.Message}");
        }
    }

    public async Task<(bool Success, string Message)> AddCustomerPointsAsync(int customerId, int points, string reason)
    {
        try
        {
            using var req = CreateRequest(HttpMethod.Post, $"{BaseUrl}/api/v1/customers/{customerId}/add-points", new
            {
                pointsToAdd = points,
                note = reason
            });
            var res = await _httpClient.SendAsync(req);
            var body = await res.Content.ReadAsStringAsync();
            if (!res.IsSuccessStatusCode)
                return (false, ExtractErrorMessage(body, (int)res.StatusCode));
            return (true, $"Đã cộng {points} điểm thành công!");
        }
        catch (Exception ex)
        {
            return (false, $"Lỗi cộng điểm: {ex.Message}");
        }
    }

    #endregion

    #region Promotions & Discount Rules

    public async Task<(bool Success, string Message, List<PromotionItem> Items)> GetAllPromotionsAsync()
    {
        var list = new List<PromotionItem>();
        try
        {
            using var req = CreateRequest(HttpMethod.Get, $"{BaseUrl}/api/v1/promotions?page=1&pageSize=100");
            var res = await _httpClient.SendAsync(req);
            var body = await res.Content.ReadAsStringAsync();
            if (!res.IsSuccessStatusCode)
                return (false, ExtractErrorMessage(body, (int)res.StatusCode), list);

            using var doc = JsonDocument.Parse(body);
            if (doc.RootElement.TryGetProperty("data", out var data) && data.TryGetProperty("items", out var items) && items.ValueKind == JsonValueKind.Array)
            {
                foreach (var el in items.EnumerateArray())
                {
                    list.Add(new PromotionItem
                    {
                        PromotionId = el.TryGetProperty("promotionId", out var id) ? id.GetInt32() : 0,
                        PromotionCode = el.TryGetProperty("promotionCode", out var code) ? code.GetString() ?? "" : "",
                        PromotionName = el.TryGetProperty("promotionName", out var name) ? name.GetString() ?? "" : "",
                        Description = el.TryGetProperty("description", out var desc) ? desc.GetString() ?? "" : "",
                        DiscountType = el.TryGetProperty("discountType", out var dt) ? dt.GetString() ?? "Percentage" : "Percentage",
                        DiscountValue = el.TryGetProperty("discountValue", out var dv) ? dv.GetDecimal() : 0,
                        MinimumOrderAmount = el.TryGetProperty("minimumOrderAmount", out var mo) ? mo.GetDecimal() : 0,
                        MaximumDiscountAmount = el.TryGetProperty("maximumDiscountAmount", out var md) && md.ValueKind != JsonValueKind.Null ? md.GetDecimal() : null,
                        StartDate = el.TryGetProperty("startDate", out var sd) && DateTime.TryParse(sd.GetString(), out var sDt) ? sDt : DateTime.Now,
                        EndDate = el.TryGetProperty("endDate", out var ed) && DateTime.TryParse(ed.GetString(), out var eDt) ? eDt : DateTime.Now.AddDays(30),
                        IsActive = !el.TryGetProperty("isActive", out var ia) || ia.GetBoolean()
                    });
                }
            }
            return (true, "OK", list);
        }
        catch (Exception ex)
        {
            return (false, $"Lỗi tải khuyến mãi: {ex.Message}", list);
        }
    }

    public async Task<(bool Success, string Message)> CreatePromotionAsync(
        string code, string name, string discountType, decimal discountValue, decimal minOrder, DateTime startDate, DateTime endDate)
    {
        try
        {
            using var req = CreateRequest(HttpMethod.Post, $"{BaseUrl}/api/v1/promotions", new
            {
                promotionCode = code.Trim().ToUpperInvariant(),
                promotionName = name.Trim(),
                discountType = discountType,
                discountValue = discountValue,
                minimumOrderAmount = minOrder,
                startDate = startDate,
                endDate = endDate,
                isActive = true
            });
            var res = await _httpClient.SendAsync(req);
            var body = await res.Content.ReadAsStringAsync();
            if (!res.IsSuccessStatusCode)
                return (false, ExtractErrorMessage(body, (int)res.StatusCode));
            return (true, "Đã tạo chương trình khuyến mãi mới!");
        }
        catch (Exception ex)
        {
            return (false, $"Lỗi tạo khuyến mãi: {ex.Message}");
        }
    }

    public async Task<(bool Success, string Message)> DeletePromotionAsync(int promotionId)
    {
        try
        {
            using var req = CreateRequest(HttpMethod.Delete, $"{BaseUrl}/api/v1/promotions/{promotionId}");
            var res = await _httpClient.SendAsync(req);
            var body = await res.Content.ReadAsStringAsync();
            if (!res.IsSuccessStatusCode)
                return (false, ExtractErrorMessage(body, (int)res.StatusCode));
            return (true, "Đã xóa khuyến mãi!");
        }
        catch (Exception ex)
        {
            return (false, $"Lỗi xóa khuyến mãi: {ex.Message}");
        }
    }

    public async Task<(bool Success, string Message, List<DiscountRuleItem> Rules, List<ExpiringProductItem> Expiring)> GetDiscountRulesAndExpiringAsync()
    {
        var rules = new List<DiscountRuleItem>();
        var expiring = new List<ExpiringProductItem>();
        try
        {
            using var req1 = CreateRequest(HttpMethod.Get, $"{BaseUrl}/api/v1/discount-rules?includeInactive=true");
            var res1 = await _httpClient.SendAsync(req1);
            if (!res1.IsSuccessStatusCode)
                return (false, ExtractErrorMessage(await res1.Content.ReadAsStringAsync(), (int)res1.StatusCode), rules, expiring);
            if (res1.IsSuccessStatusCode)
            {
                var body1 = await res1.Content.ReadAsStringAsync();
                using var doc1 = JsonDocument.Parse(body1);
                if (doc1.RootElement.TryGetProperty("data", out var data1) && data1.ValueKind == JsonValueKind.Array)
                {
                    foreach (var el in data1.EnumerateArray())
                    {
                        rules.Add(new DiscountRuleItem
                        {
                            RuleId = el.TryGetProperty("ruleId", out var id) ? id.GetInt32() : (el.TryGetProperty("discountRuleId", out var id2) ? id2.GetInt32() : 0),
                            RuleName = el.TryGetProperty("description", out var rn) ? rn.GetString() ?? "" : "",
                            DaysBeforeExpiry = el.TryGetProperty("daysBeforeExpiry", out var db) ? db.GetInt32() : 0,
                            DiscountPercent = el.TryGetProperty("discountPercent", out var dp) ? dp.GetDecimal() : 0,
                            IsActive = !el.TryGetProperty("isActive", out var ia) || ia.GetBoolean()
                        });
                    }
                }
            }

            using var req2 = CreateRequest(HttpMethod.Get, $"{BaseUrl}/api/v1/discount-rules/expiring-products");
            var res2 = await _httpClient.SendAsync(req2);
            if (!res2.IsSuccessStatusCode)
                return (false, ExtractErrorMessage(await res2.Content.ReadAsStringAsync(), (int)res2.StatusCode), rules, expiring);
            if (res2.IsSuccessStatusCode)
            {
                var body2 = await res2.Content.ReadAsStringAsync();
                using var doc2 = JsonDocument.Parse(body2);
                if (doc2.RootElement.TryGetProperty("data", out var data2) && data2.ValueKind == JsonValueKind.Array)
                {
                    foreach (var el in data2.EnumerateArray())
                    {
                        expiring.Add(new ExpiringProductItem
                        {
                            ProductId = el.TryGetProperty("productId", out var pi) ? pi.GetInt32() : 0,
                            ProductName = el.TryGetProperty("productName", out var pn) ? pn.GetString() ?? "" : "",
                            Barcode = el.TryGetProperty("barcode", out var bc) ? bc.GetString() ?? "" : "",
                            DaysRemaining = el.TryGetProperty("daysRemaining", out var dr) ? dr.GetInt32() : 0,
                            OriginalPrice = el.TryGetProperty("originalPrice", out var op) ? op.GetDecimal() : 0,
                            SuggestedDiscountPercent = el.TryGetProperty("discountPercent", out var dp) ? dp.GetDecimal() : 0,
                            DiscountedPrice = el.TryGetProperty("clearancePrice", out var dcp) ? dcp.GetDecimal() : 0
                        });
                    }
                }
            }

            return (true, "OK", rules, expiring);
        }
        catch (Exception ex)
        {
            return (false, $"Lỗi tải quy tắc giảm giá cận hạn: {ex.Message}", rules, expiring);
        }
    }

    public async Task<(bool Success, string Message)> CreateDiscountRuleAsync(string ruleName, int daysBeforeExpiry, decimal discountPercent)
    {
        try
        {
            using var req = CreateRequest(HttpMethod.Post, $"{BaseUrl}/api/v1/discount-rules", new
            {
                description = ruleName.Trim(),
                daysBeforeExpiry = daysBeforeExpiry,
                discountPercent = discountPercent,
                isActive = true
            });
            var res = await _httpClient.SendAsync(req);
            var body = await res.Content.ReadAsStringAsync();
            if (!res.IsSuccessStatusCode)
                return (false, ExtractErrorMessage(body, (int)res.StatusCode));
            return (true, "Đã thêm quy tắc giảm giá cận hạn!");
        }
        catch (Exception ex)
        {
            return (false, $"Lỗi tạo quy tắc: {ex.Message}");
        }
    }

    public async Task<(bool Success, string Message)> DeleteDiscountRuleAsync(int ruleId)
    {
        try
        {
            using var req = CreateRequest(HttpMethod.Delete, $"{BaseUrl}/api/v1/discount-rules/{ruleId}");
            var res = await _httpClient.SendAsync(req);
            var body = await res.Content.ReadAsStringAsync();
            if (!res.IsSuccessStatusCode)
                return (false, ExtractErrorMessage(body, (int)res.StatusCode));
            return (true, "Đã xóa quy tắc giảm giá!");
        }
        catch (Exception ex)
        {
            return (false, $"Lỗi xóa quy tắc: {ex.Message}");
        }
    }

    #endregion

    #region Reports

    public async Task<(bool Success, string Message, RevenueProfitSummary? Summary)> GetRevenueProfitReportAsync(DateTime startDate, DateTime endDate)
    {
        try
        {
            string url = $"{BaseUrl}/api/v1/reports/revenue-profit?startDate={startDate:yyyy-MM-dd}&endDate={endDate:yyyy-MM-dd}{ReportBranchFilter}";
            using var req = CreateRequest(HttpMethod.Get, url);
            var res = await _httpClient.SendAsync(req);
            var body = await res.Content.ReadAsStringAsync();
            if (!res.IsSuccessStatusCode)
                return (false, ExtractErrorMessage(body, (int)res.StatusCode), null);

            using var doc = JsonDocument.Parse(body);
            if (doc.RootElement.TryGetProperty("data", out var data))
            {
                var summary = new RevenueProfitSummary
                {
                    TotalOrders = data.TryGetProperty("totalOrders", out var to) ? to.GetInt32() : 0,
                    TotalRevenue = data.TryGetProperty("totalRevenue", out var tr) ? tr.GetDecimal() : 0,
                    TotalCost = data.TryGetProperty("totalCost", out var tc) ? tc.GetDecimal() : 0,
                    TotalLoss = data.TryGetProperty("totalLossAmount", out var tl) ? tl.GetDecimal() : 0,
                    GrossProfit = data.TryGetProperty("grossProfit", out var gp) ? gp.GetDecimal() : 0,
                    ProfitMargin = data.TryGetProperty("profitMargin", out var pm) ? pm.GetDecimal() : 0,
                    AvgOrderValue = data.TryGetProperty("averageOrderValue", out var aov) ? aov.GetDecimal() : 0
                };
                if (data.TryGetProperty("paymentBreakdown", out var pb) && pb.ValueKind == JsonValueKind.Object)
                {
                    summary.CashSales = pb.TryGetProperty("cash", out var c) ? c.GetDecimal() : 0;
                    summary.QrSales = pb.TryGetProperty("qrCode", out var q) ? q.GetDecimal() : 0;
                    summary.CardSales = pb.TryGetProperty("creditCard", out var cr) ? cr.GetDecimal() : 0;
                }
                return (true, "OK", summary);
            }
            return (false, "Không đọc được báo cáo doanh thu.", null);
        }
        catch (Exception ex)
        {
            return (false, $"Lỗi tải báo cáo doanh thu: {ex.Message}", null);
        }
    }

    public async Task<(bool Success, string Message, List<BestSellerReportItem> Items)> GetBestSellersReportAsync(DateTime startDate, DateTime endDate, int top = 20)
    {
        var list = new List<BestSellerReportItem>();
        try
        {
            int days = Math.Max(1, (endDate.Date - startDate.Date).Days + 1);
            string url = $"{BaseUrl}/api/v1/reports/best-sellers?days={days}&top={top}{ReportBranchFilter}";
            using var req = CreateRequest(HttpMethod.Get, url);
            var res = await _httpClient.SendAsync(req);
            var body = await res.Content.ReadAsStringAsync();
            if (!res.IsSuccessStatusCode)
                return (false, ExtractErrorMessage(body, (int)res.StatusCode), list);

            using var doc = JsonDocument.Parse(body);
            if (doc.RootElement.TryGetProperty("data", out var data) && data.ValueKind == JsonValueKind.Array)
            {
                int rank = 1;
                foreach (var el in data.EnumerateArray())
                {
                    list.Add(new BestSellerReportItem
                    {
                        Rank = rank++,
                        Barcode = el.TryGetProperty("barcode", out var bc) ? bc.GetString() ?? "" : "",
                        ProductName = el.TryGetProperty("productName", out var pn) ? pn.GetString() ?? "" : "",
                        CategoryName = el.TryGetProperty("categoryName", out var cn) ? cn.GetString() ?? "" : "",
                        TotalQuantity = el.TryGetProperty("totalQuantity", out var tq) ? tq.GetInt32() : (el.TryGetProperty("quantitySold", out var qs) ? qs.GetInt32() : 0),
                        TotalRevenue = el.TryGetProperty("totalRevenue", out var tr) ? tr.GetDecimal() : (el.TryGetProperty("revenue", out var rv) ? rv.GetDecimal() : 0)
                    });
                }
            }
            return (true, "OK", list);
        }
        catch (Exception ex)
        {
            return (false, $"Lỗi tải top bán chạy: {ex.Message}", list);
        }
    }

    public async Task<(bool Success, string Message, List<ShiftSessionInfo> Sessions)> GetShiftHistoryAsync(DateTime? fromDate = null, DateTime? toDate = null)
    {
        var list = new List<ShiftSessionInfo>();
        try
        {
            string url = $"{BaseUrl}/api/v1/shifts/sessions/history?branchId={AuthService.CurrentUser.BranchId ?? 1}";
            if (fromDate.HasValue) url += $"&fromDate={fromDate.Value:yyyy-MM-dd}";
            if (toDate.HasValue) url += $"&toDate={toDate.Value.Date.AddDays(1).AddTicks(-1):yyyy-MM-ddTHH:mm:ss.fffffff}";

            using var req = CreateRequest(HttpMethod.Get, url);
            var res = await _httpClient.SendAsync(req);
            var body = await res.Content.ReadAsStringAsync();
            if (!res.IsSuccessStatusCode)
                return (false, ExtractErrorMessage(body, (int)res.StatusCode), list);

            using var doc = JsonDocument.Parse(body);
            if (doc.RootElement.TryGetProperty("data", out var data) && data.ValueKind == JsonValueKind.Array)
            {
                foreach (var el in data.EnumerateArray())
                    list.Add(ParseShiftSession(el));
            }
            return (true, "OK", list);
        }
        catch (Exception ex)
        {
            return (false, $"Lỗi tải lịch sử ca trực: {ex.Message}", list);
        }
    }

    #endregion

    #region Employees & Admin Users & Online Workstations

    public async Task<(bool Success, string Message, List<AdminEmployeeItem> Employees, List<AttendanceItem> Attendances)> GetEmployeesAndAttendanceAsync()
    {
        var emps = new List<AdminEmployeeItem>();
        var atts = new List<AttendanceItem>();
        try
        {
            using var req = CreateRequest(HttpMethod.Get, $"{BaseUrl}/api/employees");
            var res = await _httpClient.SendAsync(req);
            var body = await res.Content.ReadAsStringAsync();
            if (!res.IsSuccessStatusCode)
                return (false, ExtractErrorMessage(body, (int)res.StatusCode), emps, atts);

            using var doc = JsonDocument.Parse(body);
            if (doc.RootElement.TryGetProperty("data", out var data))
            {
                if (data.TryGetProperty("employees", out var empArr) && empArr.ValueKind == JsonValueKind.Array)
                {
                    foreach (var el in empArr.EnumerateArray())
                    {
                        emps.Add(new AdminEmployeeItem
                        {
                            EmployeeId = el.TryGetProperty("employeeId", out var ei) ? ei.GetInt32() : 0,
                            EmployeeCode = el.TryGetProperty("employeeCode", out var ec) ? ec.GetString() ?? "" : "",
                            FullName = el.TryGetProperty("fullName", out var fn) ? fn.GetString() ?? "" : "",
                            Phone = el.TryGetProperty("phone", out var ph) ? ph.GetString() ?? "" : "",
                            Role = el.TryGetProperty("role", out var rl) ? rl.GetString() ?? "Staff" : "Staff",
                            ShiftName = el.TryGetProperty("shiftName", out var sn) ? sn.GetString() ?? "" : "",
                            Department = el.TryGetProperty("department", out var dp) ? dp.GetString() ?? "" : "",
                            Status = el.TryGetProperty("status", out var st) ? st.GetString() ?? "Active" : "Active",
                            IsOnline = el.TryGetProperty("isOnline", out var io) && io.ValueKind == JsonValueKind.True,
                            CurrentMachine = el.TryGetProperty("currentMachine", out var cm) ? cm.GetString() ?? "N/A" : "N/A"
                        });
                    }
                }
                if (data.TryGetProperty("attendances", out var attArr) && attArr.ValueKind == JsonValueKind.Array)
                {
                    foreach (var el in attArr.EnumerateArray())
                    {
                        atts.Add(new AttendanceItem
                        {
                            EmployeeCode = el.TryGetProperty("employeeCode", out var ec) ? ec.GetString() ?? "" : "",
                            FullName = el.TryGetProperty("fullName", out var fn) ? fn.GetString() ?? "" : "",
                            ShiftName = el.TryGetProperty("shiftName", out var sn) ? sn.GetString() ?? "" : "",
                            CheckIn = el.TryGetProperty("checkIn", out var ci) ? ci.GetString() ?? "" : "",
                            CheckOut = el.TryGetProperty("checkOut", out var co) ? co.GetString() ?? "" : "",
                            WorkingHours = el.TryGetProperty("workingHours", out var wh) ? wh.GetString() ?? "" : "",
                            LateMinute = el.TryGetProperty("lateMinute", out var lm) ? lm.GetInt32() : 0,
                            Status = el.TryGetProperty("status", out var st) ? st.GetString() ?? "" : ""
                        });
                    }
                }
            }
            return (true, "OK", emps, atts);
        }
        catch (Exception ex)
        {
            return (false, $"Lỗi tải nhân viên: {ex.Message}", emps, atts);
        }
    }

    public async Task<(bool Success, string Message, List<OnlineWorkstationItem> Items)> GetOnlineWorkstationsAsync()
    {
        var list = new List<OnlineWorkstationItem>();
        try
        {
            using var req = CreateRequest(HttpMethod.Get, $"{BaseUrl}/api/v1/shifts/sessions/online-workstations?branchId={AuthService.CurrentUser.BranchId ?? 1}");
            var res = await _httpClient.SendAsync(req);
            var body = await res.Content.ReadAsStringAsync();
            if (!res.IsSuccessStatusCode)
                return (false, ExtractErrorMessage(body, (int)res.StatusCode), list);

            using var doc = JsonDocument.Parse(body);
            if (doc.RootElement.TryGetProperty("data", out var data) && data.ValueKind == JsonValueKind.Array)
            {
                foreach (var el in data.EnumerateArray())
                {
                    list.Add(new OnlineWorkstationItem
                    {
                        UserId = el.TryGetProperty("userId", out var ui) ? ui.GetInt32() : 0,
                        Username = el.TryGetProperty("username", out var un) ? un.GetString() ?? "" : "",
                        FullName = el.TryGetProperty("fullName", out var fn) ? fn.GetString() ?? "" : "",
                        Role = el.TryGetProperty("role", out var rl) ? rl.GetString() ?? "" : "",
                        WorkstationName = el.TryGetProperty("workstationName", out var wn) ? wn.GetString() ?? "N/A" : "N/A",
                        IsOnline = el.TryGetProperty("isOnline", out var io) && io.ValueKind == JsonValueKind.True,
                        ActiveSessionId = el.TryGetProperty("activeSessionId", out var asi) && asi.ValueKind == JsonValueKind.Number ? asi.GetInt32() : null,
                        ActiveShiftName = el.TryGetProperty("activeShiftName", out var asn) ? asn.GetString() ?? "" : "",
                        CurrentSessionRevenue = el.TryGetProperty("currentSessionRevenue", out var csr) ? csr.GetDecimal() : 0,
                        CurrentSessionOrdersCount = el.TryGetProperty("currentSessionOrdersCount", out var cso) ? cso.GetInt32() : 0
                    });
                }
            }
            return (true, "OK", list);
        }
        catch (Exception ex)
        {
            return (false, $"Lỗi tải trạm POS online: {ex.Message}", list);
        }
    }

    public async Task<(bool Success, string Message, List<AdminUserAccountItem> Users)> GetAdminUsersAsync(string? search = null)
    {
        var list = new List<AdminUserAccountItem>();
        try
        {
            string url = $"{BaseUrl}/api/admin/users?page=1&pageSize=100";
            if (!string.IsNullOrWhiteSpace(search))
                url += $"&search={Uri.EscapeDataString(search.Trim())}";

            using var req = CreateRequest(HttpMethod.Get, url);
            var res = await _httpClient.SendAsync(req);
            var body = await res.Content.ReadAsStringAsync();
            if (!res.IsSuccessStatusCode)
                return (false, ExtractErrorMessage(body, (int)res.StatusCode), list);

            using var doc = JsonDocument.Parse(body);
            if (doc.RootElement.TryGetProperty("data", out var data) && data.TryGetProperty("items", out var items) && items.ValueKind == JsonValueKind.Array)
            {
                foreach (var el in items.EnumerateArray())
                {
                    list.Add(new AdminUserAccountItem
                    {
                        UserId = el.TryGetProperty("userId", out var ui) ? ui.GetInt32() : 0,
                        Username = el.TryGetProperty("username", out var un) ? un.GetString() ?? "" : "",
                        FullName = el.TryGetProperty("fullName", out var fn) ? fn.GetString() ?? "" : "",
                        Email = el.TryGetProperty("email", out var em) ? em.GetString() ?? "" : "",
                        PhoneNumber = el.TryGetProperty("phoneNumber", out var pn) ? pn.GetString() ?? "" : "",
                        Role = el.TryGetProperty("role", out var rl) ? rl.GetString() ?? "Staff" : "Staff",
                        Status = el.TryGetProperty("status", out var st) ? st.GetString() ?? "Active" : "Active",
                        BranchId = el.TryGetProperty("branchId", out var bi) && bi.ValueKind == JsonValueKind.Number ? bi.GetInt32() : null
                    });
                }
            }
            return (true, "OK", list);
        }
        catch (Exception ex)
        {
            return (false, $"Lỗi tải tài khoản hệ thống: {ex.Message}", list);
        }
    }

    public async Task<(bool Success, string Message)> CreateStaffAccountAsync(string username, string password, string fullName, string? email, string? phone, int roleInt)
    {
        try
        {
            using var req = CreateRequest(HttpMethod.Post, $"{BaseUrl}/api/Auth/create-staff", new
            {
                username = username.Trim(),
                password = password,
                fullName = fullName.Trim(),
                email = string.IsNullOrWhiteSpace(email) ? null : email.Trim(),
                phoneNumber = string.IsNullOrWhiteSpace(phone) ? null : phone.Trim(),
                role = roleInt, // 2 = Staff, 1 = Manager, 0 = Admin
                branchId = 1
            });
            var res = await _httpClient.SendAsync(req);
            var body = await res.Content.ReadAsStringAsync();
            if (!res.IsSuccessStatusCode)
                return (false, ExtractErrorMessage(body, (int)res.StatusCode));

            return (true, $"Đã cấp tài khoản '{username}' thành công!");
        }
        catch (Exception ex)
        {
            return (false, $"Lỗi cấp tài khoản Staff: {ex.Message}");
        }
    }

    public async Task<(bool Success, string Message)> LockAdminUserAsync(int userId)
    {
        try
        {
            using var req = CreateRequest(HttpMethod.Delete, $"{BaseUrl}/api/admin/users/{userId}");
            var res = await _httpClient.SendAsync(req);
            var body = await res.Content.ReadAsStringAsync();
            if (!res.IsSuccessStatusCode)
                return (false, ExtractErrorMessage(body, (int)res.StatusCode));
            return (true, "Đã khóa tài khoản nhân viên thành công!");
        }
        catch (Exception ex)
        {
            return (false, $"Lỗi khóa tài khoản: {ex.Message}");
        }
    }

    #endregion
}
