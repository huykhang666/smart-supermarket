using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using SmartSupermarket.POS.Models;

namespace SmartSupermarket.POS.Services;

public partial class ApiService
{
    private static readonly HttpClient _httpClient = new() { Timeout = TimeSpan.FromSeconds(12) };
    private static readonly HttpClient _aiHttpClient = new() { Timeout = TimeSpan.FromSeconds(90) };

    public string BaseUrl
    {
        get => string.IsNullOrWhiteSpace(AppSettingsService.Current.ApiBaseUrl)
            ? "http://localhost:5137"
            : AppSettingsService.Current.ApiBaseUrl.TrimEnd('/');
        set => AppSettingsService.Current.ApiBaseUrl = value;
    }

    public ApiService()
    {
        EnsureBackendRunning();
    }

    private static HttpRequestMessage CreateRequest(HttpMethod method, string url, object? body = null)
    {
        var req = new HttpRequestMessage(method, url);
        var token = AuthService.CurrentUser.Token;
        if (!string.IsNullOrWhiteSpace(token))
        {
            req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        }
        if (body != null)
        {
            var json = JsonSerializer.Serialize(body);
            req.Content = new StringContent(json, Encoding.UTF8, "application/json");
        }
        return req;
    }

    internal static string ExtractErrorMessage(string body, int statusCode)
    {
        try
        {
            if (!string.IsNullOrWhiteSpace(body))
            {
                using var doc = JsonDocument.Parse(body);
                var root = doc.RootElement;
                if (root.TryGetProperty("message", out var msg) && msg.ValueKind == JsonValueKind.String)
                    return msg.GetString() ?? $"Lỗi HTTP {statusCode}";
                if (root.TryGetProperty("title", out var title) && title.ValueKind == JsonValueKind.String)
                    return title.GetString() ?? $"Lỗi HTTP {statusCode}";
            }
        }
        catch { }

        if (statusCode == 401) return "Phiên đăng nhập chưa có JWT token hợp lệ hoặc đã hết hạn (401).";
        if (statusCode == 403) return "Tài khoản hiện tại không đủ quyền thực hiện thao tác này (403).";
        return $"Lỗi máy chủ (HTTP {statusCode}).";
    }

    /// <summary>
    /// Đảm bảo Backend API trên cổng 5137 luôn chạy ngầm
    /// </summary>
    public static void EnsureBackendRunning()
    {
        try
        {
            using var client = new HttpClient { Timeout = TimeSpan.FromMilliseconds(400) };
            var res = client.GetAsync("http://localhost:5137/health/live").GetAwaiter().GetResult();
            if (res.IsSuccessStatusCode) return;
        }
        catch
        {
            try
            {
                var candidatePaths = new[]
                {
                    Path.Combine(AppDomain.CurrentDomain.BaseDirectory, @"..\..\..\..\Backend\bin\Debug\net10.0\SmartSupermarket.Backend.exe"),
                    Path.Combine(Directory.GetCurrentDirectory(), @"Backend\bin\Debug\net10.0\SmartSupermarket.Backend.exe"),
                    @"C:\Users\MINH TRIEN\OneDrive\Desktop\smart-supermarket\Backend\bin\Debug\net10.0\SmartSupermarket.Backend.exe"
                };

                foreach (var path in candidatePaths)
                {
                    var fullPath = Path.GetFullPath(path);
                    if (File.Exists(fullPath))
                    {
                        var psi = new ProcessStartInfo
                        {
                            FileName = fullPath,
                            WorkingDirectory = Path.GetDirectoryName(fullPath),
                            CreateNoWindow = true,
                            UseShellExecute = false
                        };
                        Process.Start(psi);
                        break;
                    }
                }
            }
            catch { }
        }
    }

    public async Task<(bool Online, long LatencyMs, string Message)> CheckApiHealthAsync()
    {
        var sw = Stopwatch.StartNew();
        try
        {
            using var req = CreateRequest(HttpMethod.Get, $"{BaseUrl}/health/live");
            var res = await _httpClient.SendAsync(req);
            sw.Stop();
            if (res.IsSuccessStatusCode)
                return (true, sw.ElapsedMilliseconds, $"Kết nối thành công ({BaseUrl}) • Độ trễ: {sw.ElapsedMilliseconds}ms");
            return (false, sw.ElapsedMilliseconds, ExtractErrorMessage(await res.Content.ReadAsStringAsync(), (int)res.StatusCode));
        }
        catch (Exception ex)
        {
            sw.Stop();
            return (false, sw.ElapsedMilliseconds, $"Không thể kết nối tới {BaseUrl}: {ex.Message}");
        }
    }

    #region Products & Inventory

    public async Task<List<ProductItem>> GetProductsAsync()
    {
        var list = new List<ProductItem>();

        try
        {
            using var req = CreateRequest(HttpMethod.Get, $"{BaseUrl}/api/products?page=1&pageSize=300");
            var res = await _httpClient.SendAsync(req);
            if (res.IsSuccessStatusCode)
            {
                var content = await res.Content.ReadAsStringAsync();
                using var doc = JsonDocument.Parse(content);
                var root = doc.RootElement;
                if (root.TryGetProperty("data", out var data) && data.TryGetProperty("items", out var items) && items.ValueKind == JsonValueKind.Array)
                {
                    foreach (var el in items.EnumerateArray())
                        list.Add(ParseProductItem(el));
                }
            }
        }
        catch { }

        if (list.Count > 0) return list;

        try
        {
            using var req = CreateRequest(HttpMethod.Get, $"{BaseUrl}/api/products/sample");
            var res = await _httpClient.SendAsync(req);
            if (res.IsSuccessStatusCode)
            {
                var content = await res.Content.ReadAsStringAsync();
                using var doc = JsonDocument.Parse(content);
                var root = doc.RootElement;
                if (root.TryGetProperty("data", out var items) && items.ValueKind == JsonValueKind.Array)
                {
                    foreach (var el in items.EnumerateArray())
                        list.Add(ParseProductItem(el));
                }
            }
        }
        catch { }

        if (list.Count == 0) list = LoadDirectFromSeedJson();
        return list;
    }

    public async Task<ProductItem?> GetProductByBarcodeAsync(string barcode)
    {
        if (string.IsNullOrWhiteSpace(barcode)) return null;
        try
        {
            using var req = CreateRequest(HttpMethod.Get, $"{BaseUrl}/api/products/barcode/{Uri.EscapeDataString(barcode.Trim())}");
            var res = await _httpClient.SendAsync(req);
            if (res.IsSuccessStatusCode)
            {
                var content = await res.Content.ReadAsStringAsync();
                using var doc = JsonDocument.Parse(content);
                var root = doc.RootElement;
                var data = root.TryGetProperty("data", out var d) ? d : root;
                if (data.ValueKind == JsonValueKind.Object)
                    return ParseProductItem(data);
            }
        }
        catch { }
        return null;
    }

    public async Task<(bool Success, string Message, List<InventoryBatchItem> Data)> GetInventoryBatchesAsync()
    {
        var list = new List<InventoryBatchItem>();
        try
        {
            using var req = CreateRequest(HttpMethod.Get, $"{BaseUrl}/api/inventory/batches");
            var res = await _httpClient.SendAsync(req);
            var body = await res.Content.ReadAsStringAsync();
            if (!res.IsSuccessStatusCode)
                return (false, ExtractErrorMessage(body, (int)res.StatusCode), list);

            using var doc = JsonDocument.Parse(body);
            if (doc.RootElement.TryGetProperty("data", out var data) && data.ValueKind == JsonValueKind.Array)
            {
                foreach (var el in data.EnumerateArray())
                {
                    list.Add(new InventoryBatchItem
                    {
                        BatchId = el.TryGetProperty("batchId", out var bi) ? bi.GetInt32() : 0,
                        BatchCode = el.TryGetProperty("batchCode", out var bc) ? bc.GetString() ?? "" : "",
                        ProductName = el.TryGetProperty("productName", out var pn) ? pn.GetString() ?? "" : "",
                        Quantity = el.TryGetProperty("quantity", out var q) ? q.GetString() ?? "" : "",
                        ExpiryDate = el.TryGetProperty("expiryDate", out var ed) ? ed.GetString() ?? "" : "",
                        Location = el.TryGetProperty("location", out var loc) ? loc.GetString() ?? "" : "",
                        Status = el.TryGetProperty("status", out var st) ? st.GetString() ?? "" : ""
                    });
                }
            }
            return (true, $"Đã tải {list.Count} lô hàng.", list);
        }
        catch (Exception ex)
        {
            return (false, $"Lỗi tải danh sách lô hàng: {ex.Message}", list);
        }
    }

    private static ProductItem ParseProductItem(JsonElement el)
    {
        int id = el.TryGetProperty("productId", out var pid) ? pid.GetInt32()
               : el.TryGetProperty("id", out var idProp) ? idProp.GetInt32() : 0;

        string name = el.TryGetProperty("productName", out var pn) ? pn.GetString() ?? "" : "";
        string barcode = el.TryGetProperty("barcode", out var bc) ? bc.GetString() ?? "" : "";
        string category = el.TryGetProperty("categoryName", out var cn) ? cn.GetString() ?? "Khác" : "Khác";
        int? categoryId = el.TryGetProperty("categoryId", out var cid) && cid.ValueKind == JsonValueKind.Number ? cid.GetInt32() : null;
        decimal price = el.TryGetProperty("price", out var pr) ? pr.GetDecimal() : 0;
        decimal? costPrice = el.TryGetProperty("costPrice", out var cp) && cp.ValueKind != JsonValueKind.Null ? cp.GetDecimal() : null;
        string image = el.TryGetProperty("imageUrl", out var iu) ? iu.GetString() ?? "" : "";
        string unit = el.TryGetProperty("unit", out var un) ? un.GetString() ?? "Cái" : "Cái";
        int stock = el.TryGetProperty("stock", out var st) && st.ValueKind != JsonValueKind.Null ? st.GetInt32() : 50;
        string status = el.TryGetProperty("statusName", out var sn) ? sn.GetString() ?? "Đang bán" : "Đang bán";
        bool isNearExpiry = el.TryGetProperty("isNearExpiry", out var ine) && ine.ValueKind == JsonValueKind.True;
        bool isExpired = el.TryGetProperty("isExpired", out var iex) && iex.ValueKind == JsonValueKind.True;

        return new ProductItem
        {
            ProductId = id,
            ProductName = name,
            Barcode = barcode,
            CategoryName = category,
            CategoryId = categoryId,
            Price = price,
            CostPrice = costPrice,
            ImageUrl = image,
            Unit = unit,
            Stock = stock,
            Status = status,
            IsNearExpiry = isNearExpiry,
            IsExpired = isExpired
        };
    }

    private static List<ProductItem> LoadDirectFromSeedJson()
    {
        var list = new List<ProductItem>();
        try
        {
            var candidatePaths = new[]
            {
                Path.Combine(AppDomain.CurrentDomain.BaseDirectory, @"..\..\..\..\Backend\Data\products_seed.json"),
                Path.Combine(Directory.GetCurrentDirectory(), @"Backend\Data\products_seed.json"),
                @"C:\Users\MINH TRIEN\OneDrive\Desktop\smart-supermarket\Backend\Data\products_seed.json"
            };

            foreach (var path in candidatePaths)
            {
                var fullPath = Path.GetFullPath(path);
                if (File.Exists(fullPath))
                {
                    var json = File.ReadAllText(fullPath);
                    using var doc = JsonDocument.Parse(json);
                    if (doc.RootElement.ValueKind == JsonValueKind.Array)
                    {
                        foreach (var el in doc.RootElement.EnumerateArray())
                            list.Add(ParseProductItem(el));
                    }
                    break;
                }
            }
        }
        catch { }

        return list;
    }

    #endregion

    #region Orders & Checkout & Return

    public async Task<(bool Success, string Message, List<OrderItem> Orders)> GetOrdersAsync(int? employeeId = null)
    {
        try
        {
            var employeeFilter = employeeId.HasValue ? $"&employeeId={employeeId.Value}" : "";
            using var req = CreateRequest(HttpMethod.Get, $"{BaseUrl}/api/v1/orders?page=1&pageSize=100{employeeFilter}");
            using var response = await _httpClient.SendAsync(req);
            var body = await response.Content.ReadAsStringAsync();
            if (!response.IsSuccessStatusCode)
                return (false, ExtractErrorMessage(body, (int)response.StatusCode), new());

            using var document = JsonDocument.Parse(body);
            var orders = document.RootElement.GetProperty("data").GetProperty("items")
                .EnumerateArray().Select(ParseOrderItem).ToList();
            return (true, "", orders);
        }
        catch (Exception ex)
        {
            return (false, $"Không tải được danh sách đơn: {ex.Message}", new());
        }
    }

    public async Task<(bool Success, string Message, OrderItem? Order)> GetOrderByIdAsync(int orderId)
    {
        try
        {
            using var req = CreateRequest(HttpMethod.Get, $"{BaseUrl}/api/v1/orders/{orderId}");
            var res = await _httpClient.SendAsync(req);
            var body = await res.Content.ReadAsStringAsync();
            if (!res.IsSuccessStatusCode)
                return (false, ExtractErrorMessage(body, (int)res.StatusCode), null);

            using var doc = JsonDocument.Parse(body);
            if (doc.RootElement.TryGetProperty("data", out var data) && data.ValueKind == JsonValueKind.Object)
                return (true, "OK", ParseOrderItem(data));

            return (false, "Không đọc được thông tin đơn hàng.", null);
        }
        catch (Exception ex)
        {
            return (false, $"Lỗi tra cứu đơn hàng: {ex.Message}", null);
        }
    }

    private static OrderItem ParseOrderItem(JsonElement el)
    {
        int id = el.TryGetProperty("orderId", out var oid) ? oid.GetInt32() : 0;
        string code = el.TryGetProperty("orderCode", out var oc) && oc.ValueKind == JsonValueKind.String
            ? oc.GetString() ?? $"ORD-{id:D5}"
            : $"ORD-{id:D5}";
        string cust = el.TryGetProperty("customerName", out var cn) && cn.ValueKind != JsonValueKind.Null ? cn.GetString() ?? "Khách Lẻ" : "Khách Lẻ";
        string emp = el.TryGetProperty("employeeName", out var en) && en.ValueKind != JsonValueKind.Null ? en.GetString() ?? "Thu Ngân" : "Thu Ngân";
        decimal total = el.TryGetProperty("totalAmount", out var ta) ? ta.GetDecimal() : 0;
        decimal discount = el.TryGetProperty("discountAmount", out var da) ? da.GetDecimal() : 0;
        decimal final_ = el.TryGetProperty("finalAmount", out var fa) ? fa.GetDecimal() : total;
        int payInt = el.TryGetProperty("paymentMethod", out var pm) ? pm.GetInt32() : 1;
        string payStr = payInt == 2 ? "VietQR" : payInt == 3 ? "Thẻ POS" : "Tiền mặt";
        string dateStr = el.TryGetProperty("orderDate", out var od) ? od.GetString() ?? "" : "";
        DateTime oDate = DateTime.TryParse(dateStr, out var dt) ? dt.ToLocalTime() : DateTime.Now;

        string statusStr = "Hoàn thành";
        if (el.TryGetProperty("status", out var st))
        {
            if (st.ValueKind == JsonValueKind.Number)
            {
                int sInt = st.GetInt32();
                statusStr = sInt switch
                {
                    2 => "Đã hủy",
                    3 => "Hoàn trả một phần",
                    4 => "Đã hoàn trả",
                    _ => "Hoàn thành"
                };
            }
            else if (st.ValueKind == JsonValueKind.String)
            {
                var raw = st.GetString() ?? "";
                statusStr = raw.Contains("Cancel", StringComparison.OrdinalIgnoreCase) || raw.Contains("Hủy", StringComparison.OrdinalIgnoreCase)
                    ? "Đã hủy"
                    : (raw.Contains("Refund", StringComparison.OrdinalIgnoreCase) ? "Đã hoàn trả" : "Hoàn thành");
            }
        }
        if (el.TryGetProperty("statusName", out var sn) && sn.ValueKind == JsonValueKind.String)
        {
            var rawSn = sn.GetString();
            if (!string.IsNullOrWhiteSpace(rawSn)) statusStr = rawSn;
        }

        var orderItem = new OrderItem
        {
            OrderId = id,
            OrderCode = code,
            CustomerName = cust,
            CustomerPhone = el.TryGetProperty("customerPhone", out var phone) ? phone.GetString() ?? "" : "",
            EmployeeName = emp,
            TotalAmount = total,
            DiscountAmount = discount,
            FinalAmount = final_,
            PaymentMethod = payStr,
            PaymentMethodCode = payInt,
            OrderDate = oDate,
            Status = statusStr
        };

        if (el.TryGetProperty("orderDetails", out var details) && details.ValueKind == JsonValueKind.Array)
        {
            foreach (var d in details.EnumerateArray())
            {
                orderItem.Items.Add(new CartItem
                {
                    ProductId = d.TryGetProperty("productId", out var pId) ? pId.GetInt32() : 0,
                    ProductName = d.TryGetProperty("productName", out var pName) ? pName.GetString() ?? "" : "Sản phẩm",
                    Barcode = d.TryGetProperty("barcode", out var bCode) ? bCode.GetString() ?? "" : "",
                    UnitPrice = d.TryGetProperty("unitPrice", out var uPrice) ? uPrice.GetDecimal() : 0,
                    Quantity = d.TryGetProperty("quantity", out var qty) ? qty.GetInt32() : 1
                });
            }
        }

        return orderItem;
    }

    public async Task<(bool Success, string Message, OrderItem? Order)> CreateOrderAsync(
        int employeeId,
        int? customerId,
        int? shiftSessionId,
        string? promotionCode,
        decimal finalAmount,
        int paymentMethod,
        List<CartItem> items)
    {
        try
        {
            var payload = new
            {
                employeeId,
                customerId = customerId,
                branchId = AuthService.CurrentUser.BranchId ?? 1,
                shiftSessionId = shiftSessionId,
                promotionCode = string.IsNullOrWhiteSpace(promotionCode) ? null : promotionCode,
                paymentMethod = paymentMethod,
                payments = new[]
                {
                    new { paymentMethod = paymentMethod, amountPaid = finalAmount }
                },
                items = items.Select(i => new
                {
                    productId = i.ProductId,
                    quantity = i.Quantity,
                    unitPrice = i.UnitPrice
                }).ToArray()
            };

            using var req = CreateRequest(HttpMethod.Post, $"{BaseUrl}/api/v1/orders", payload);
            var res = await _httpClient.SendAsync(req);
            var body = await res.Content.ReadAsStringAsync();

            if (!res.IsSuccessStatusCode)
                return (false, ExtractErrorMessage(body, (int)res.StatusCode), null);

            using var doc = JsonDocument.Parse(body);
            OrderItem? created = null;
            if (doc.RootElement.TryGetProperty("data", out var data) && data.ValueKind == JsonValueKind.Object)
            {
                created = ParseOrderItem(data);
            }
            return (true, "Tạo đơn hàng thành công!", created);
        }
        catch (Exception ex)
        {
            return (false, $"Lỗi kết nối máy chủ khi tạo đơn: {ex.Message}", null);
        }
    }

    public async Task<(bool Success, string Message)> CancelOrderAsync(int orderId, string reason, string? managerPin = null, string? note = null)
    {
        try
        {
            var payload = new
            {
                managerPin = managerPin,
                cancelReason = reason,
                note = note,
                cancelledByUserId = AuthService.CurrentUser.UserId
            };
            using var req = CreateRequest(HttpMethod.Post, $"{BaseUrl}/api/v1/orders/{orderId}/cancel", payload);
            var res = await _httpClient.SendAsync(req);
            var body = await res.Content.ReadAsStringAsync();
            if (!res.IsSuccessStatusCode)
                return (false, ExtractErrorMessage(body, (int)res.StatusCode));

            return (true, "Đã hủy đơn hàng thành công trên hệ thống.");
        }
        catch (Exception ex)
        {
            return (false, $"Lỗi khi hủy đơn: {ex.Message}");
        }
    }

    public async Task<(bool Success, string Message, OrderItem? UpdatedOrder)> RefundOrderAsync(
        int orderId,
        int employeeId,
        string reason,
        List<(int ProductId, int Quantity)> items)
    {
        try
        {
            var payload = new
            {
                orderId = orderId,
                employeeId,
                reason = reason,
                items = items.Select(x => new
                {
                    productId = x.ProductId,
                    quantityToRefund = x.Quantity,
                    reason = reason
                }).ToArray()
            };
            using var req = CreateRequest(HttpMethod.Post, $"{BaseUrl}/api/v1/orders/{orderId}/refund", payload);
            var res = await _httpClient.SendAsync(req);
            var body = await res.Content.ReadAsStringAsync();
            if (!res.IsSuccessStatusCode)
                return (false, ExtractErrorMessage(body, (int)res.StatusCode), null);

            OrderItem? updated = null;
            using var doc = JsonDocument.Parse(body);
            if (doc.RootElement.TryGetProperty("data", out var data) && data.ValueKind == JsonValueKind.Object)
                updated = ParseOrderItem(data);

            return (true, "Hoàn trả đơn hàng & nhập kho thành công!", updated);
        }
        catch (Exception ex)
        {
            return (false, $"Lỗi hoàn trả đơn hàng: {ex.Message}", null);
        }
    }

    #endregion

    #region Customers & Promotions

    public async Task<CustomerItem?> LookupCustomerAsync(string phone)
    {
        if (string.IsNullOrWhiteSpace(phone)) return null;

        try
        {
            using var req = CreateRequest(HttpMethod.Get, $"{BaseUrl}/api/customers/lookup?phone={Uri.EscapeDataString(phone.Trim())}");
            var res = await _httpClient.SendAsync(req);
            if (res.IsSuccessStatusCode)
            {
                var content = await res.Content.ReadAsStringAsync();
                using var doc = JsonDocument.Parse(content);
                var root = doc.RootElement;
                if (root.TryGetProperty("data", out var data) && data.ValueKind == JsonValueKind.Object)
                {
                    return new CustomerItem
                    {
                        CustomerId = data.TryGetProperty("customerId", out var cid) ? cid.GetInt32() : 0,
                        FullName = data.TryGetProperty("fullName", out var fn) ? fn.GetString() ?? "" : "",
                        PhoneNumber = data.TryGetProperty("phoneNumber", out var pn) ? pn.GetString() ?? phone : phone,
                        LoyaltyPoints = data.TryGetProperty("points", out var pt) ? pt.GetInt32() : 0,
                        Tier = data.TryGetProperty("membershipLevel", out var ml) ? ml.GetString() ?? "Thành viên" : "Thành viên"
                    };
                }
            }
        }
        catch { }

        return null;
    }

    public async Task<(bool Success, string Message, List<PromotionItem> Items)> GetActivePromotionsAsync()
    {
        var list = new List<PromotionItem>();
        try
        {
            using var req = CreateRequest(HttpMethod.Get, $"{BaseUrl}/api/v1/promotions/active");
            var res = await _httpClient.SendAsync(req);
            var body = await res.Content.ReadAsStringAsync();
            if (!res.IsSuccessStatusCode)
                return (false, ExtractErrorMessage(body, (int)res.StatusCode), list);

            using var doc = JsonDocument.Parse(body);
            if (doc.RootElement.TryGetProperty("data", out var data) && data.ValueKind == JsonValueKind.Array)
            {
                foreach (var el in data.EnumerateArray())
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

    public async Task<ApplyPromotionResult> ApplyPromotionAsync(string code, decimal orderTotal, List<CartItem> items)
    {
        try
        {
            var payload = new
            {
                promotionCode = code.Trim(),
                orderTotalAmount = orderTotal,
                items = items.Select(i => new
                {
                    productId = i.ProductId,
                    barcode = i.Barcode,
                    productName = i.ProductName,
                    categoryId = i.CategoryId,
                    quantity = i.Quantity,
                    unitPrice = i.UnitPrice
                }).ToArray()
            };

            using var req = CreateRequest(HttpMethod.Post, $"{BaseUrl}/api/v1/promotions/apply", payload);
            var res = await _httpClient.SendAsync(req);
            var body = await res.Content.ReadAsStringAsync();

            if (!res.IsSuccessStatusCode)
            {
                return new ApplyPromotionResult { IsSuccess = false, Message = ExtractErrorMessage(body, (int)res.StatusCode) };
            }

            using var doc = JsonDocument.Parse(body);
            if (doc.RootElement.TryGetProperty("data", out var data) && data.ValueKind == JsonValueKind.Object)
            {
                return new ApplyPromotionResult
                {
                    IsSuccess = data.TryGetProperty("isSuccess", out var ok) && ok.GetBoolean(),
                    Message = data.TryGetProperty("message", out var msg) ? msg.GetString() ?? "" : "",
                    PromotionCode = data.TryGetProperty("promotionCode", out var pc) ? pc.GetString() ?? code : code,
                    PromotionName = data.TryGetProperty("promotionName", out var pn) ? pn.GetString() ?? "" : "",
                    DiscountAmount = data.TryGetProperty("discountAmount", out var da) ? da.GetDecimal() : 0,
                    FinalAmount = data.TryGetProperty("finalAmount", out var fa) ? fa.GetDecimal() : orderTotal
                };
            }
        }
        catch (Exception ex)
        {
            return new ApplyPromotionResult { IsSuccess = false, Message = $"Lỗi kiểm tra khuyến mãi: {ex.Message}" };
        }

        return new ApplyPromotionResult { IsSuccess = false, Message = "Không thể áp dụng mã khuyến mãi." };
    }

    #endregion

    #region Shifts & Manager PIN & Heartbeat

    public async Task<(bool IsValid, string Message)> VerifyManagerPinAsync(string pin)
    {
        try
        {
            using var req = CreateRequest(HttpMethod.Post, $"{BaseUrl}/api/v1/shifts/sessions/verify-manager-pin", new { pin = pin.Trim() });
            var res = await _httpClient.SendAsync(req);
            var body = await res.Content.ReadAsStringAsync();
            if (res.IsSuccessStatusCode)
                return (true, "Xác thực mã PIN quản lý thành công.");

            return (false, ExtractErrorMessage(body, (int)res.StatusCode));
        }
        catch (Exception ex)
        {
            return (false, $"Lỗi xác thực PIN: {ex.Message}");
        }
    }

    public async Task<(bool Success, string Message, ShiftSessionInfo? Shift)> GetCurrentShiftAsync(int employeeId)
    {
        try
        {
            using var req = CreateRequest(HttpMethod.Get, $"{BaseUrl}/api/v1/shifts/sessions/current?employeeId={employeeId}&branchId={AuthService.CurrentUser.BranchId ?? 1}");
            var res = await _httpClient.SendAsync(req);
            var body = await res.Content.ReadAsStringAsync();
            if (res.StatusCode == System.Net.HttpStatusCode.NotFound)
                return (true, "Chưa mở ca trực.", null);

            if (!res.IsSuccessStatusCode)
                return (false, ExtractErrorMessage(body, (int)res.StatusCode), null);

            using var doc = JsonDocument.Parse(body);
            if (doc.RootElement.TryGetProperty("data", out var data) && data.ValueKind == JsonValueKind.Object)
                return (true, "OK", ParseShiftSession(data));

            return (true, "Chưa mở ca trực.", null);
        }
        catch (Exception ex)
        {
            return (false, $"Lỗi tải thông tin ca: {ex.Message}", null);
        }
    }

    public async Task<(bool Success, string Message, ShiftSessionInfo? Shift)> OpenShiftAsync(int employeeId, decimal initialCash, string workstation)
    {
        try
        {
            var payload = new
            {
                employeeId,
                branchId = AuthService.CurrentUser.BranchId ?? 1,
                workstationName = workstation,
                initialCash = initialCash
            };
            using var req = CreateRequest(HttpMethod.Post, $"{BaseUrl}/api/v1/shifts/sessions/open", payload);
            var res = await _httpClient.SendAsync(req);
            var body = await res.Content.ReadAsStringAsync();
            if (!res.IsSuccessStatusCode)
                return (false, ExtractErrorMessage(body, (int)res.StatusCode), null);

            using var doc = JsonDocument.Parse(body);
            var shift = doc.RootElement.TryGetProperty("data", out var data) ? ParseShiftSession(data) : null;
            return (true, "Mở ca làm việc thành công!", shift);
        }
        catch (Exception ex)
        {
            return (false, $"Lỗi mở ca: {ex.Message}", null);
        }
    }

    public async Task<(bool Success, string Message, ShiftSessionInfo? Shift)> CloseShiftAsync(
        int sessionId,
        decimal actualCash,
        string? discrepancyReason,
        string? managerPin,
        string? managerNote)
    {
        try
        {
            var payload = new
            {
                sessionId = sessionId,
                actualCash = actualCash,
                discrepancyReason = discrepancyReason,
                managerPin = managerPin,
                managerNote = managerNote
            };
            using var req = CreateRequest(HttpMethod.Post, $"{BaseUrl}/api/v1/shifts/sessions/close", payload);
            var res = await _httpClient.SendAsync(req);
            var body = await res.Content.ReadAsStringAsync();
            if (!res.IsSuccessStatusCode)
                return (false, ExtractErrorMessage(body, (int)res.StatusCode), null);

            using var doc = JsonDocument.Parse(body);
            var shift = doc.RootElement.TryGetProperty("data", out var data) ? ParseShiftSession(data) : null;
            return (true, "Chốt ca thành công!", shift);
        }
        catch (Exception ex)
        {
            return (false, $"Lỗi chốt ca: {ex.Message}", null);
        }
    }

    public async Task<(bool Success, string Message, List<ShiftOrderRow> Orders)> GetShiftOrdersAsync(int sessionId)
    {
        var list = new List<ShiftOrderRow>();
        try
        {
            using var req = CreateRequest(HttpMethod.Get, $"{BaseUrl}/api/v1/shifts/sessions/{sessionId}/orders");
            var res = await _httpClient.SendAsync(req);
            var body = await res.Content.ReadAsStringAsync();
            if (!res.IsSuccessStatusCode)
                return (false, ExtractErrorMessage(body, (int)res.StatusCode), list);
            using var doc = JsonDocument.Parse(body);
            if (doc.RootElement.TryGetProperty("data", out var data) && data.ValueKind == JsonValueKind.Array)
            {
                foreach (var el in data.EnumerateArray())
                {
                    list.Add(new ShiftOrderRow
                    {
                        OrderId = el.TryGetProperty("orderId", out var oi) ? oi.GetInt32() : 0,
                        OrderCode = el.TryGetProperty("orderCode", out var oc) ? oc.GetString() ?? "" : "",
                        OrderDate = el.TryGetProperty("orderDate", out var od) && DateTime.TryParse(od.GetString(), out var dt) ? dt.ToLocalTime() : DateTime.Now,
                        CustomerName = el.TryGetProperty("customerName", out var cn) ? cn.GetString() ?? "Khách Lẻ" : "Khách Lẻ",
                        PaymentMethodName = el.TryGetProperty("paymentMethodName", out var pm) ? pm.GetString() ?? "Tiền mặt" : "Tiền mặt",
                        FinalAmount = el.TryGetProperty("finalAmount", out var fa) ? fa.GetDecimal() : 0,
                        Status = el.TryGetProperty("status", out var st) ? st.GetString() ?? "Completed" : "Completed"
                    });
                }
            }
            else
                return (false, "Dữ liệu danh sách đơn trong ca không hợp lệ.", list);
        }
        catch (Exception ex)
        {
            return (false, $"Lỗi tải đơn trong ca: {ex.Message}", new());
        }
        return (true, "", list);
    }

    public async Task SendHeartbeatAsync(int userId, string workstation)
    {
        try
        {
            using var req = CreateRequest(HttpMethod.Post, $"{BaseUrl}/api/v1/shifts/sessions/heartbeat", new
            {
                userId = userId,
                workstationName = workstation
            });
            await _httpClient.SendAsync(req);
        }
        catch { }
    }

    private static ShiftSessionInfo ParseShiftSession(JsonElement el)
    {
        return new ShiftSessionInfo
        {
            SessionId = el.TryGetProperty("sessionId", out var si) ? si.GetInt32() : 0,
            ShiftName = el.TryGetProperty("shiftName", out var sn) ? sn.GetString() ?? "Ca POS" : "Ca POS",
            EmployeeId = el.TryGetProperty("employeeId", out var ei) ? ei.GetInt32() : 0,
            EmployeeName = el.TryGetProperty("employeeName", out var en) ? en.GetString() ?? AuthService.CurrentUser.FullName : AuthService.CurrentUser.FullName,
            WorkstationName = el.TryGetProperty("workstationName", out var wn) ? wn.GetString() ?? Environment.MachineName : Environment.MachineName,
            StartTime = el.TryGetProperty("startTime", out var st) && DateTime.TryParse(st.GetString(), out var sdt) ? sdt.ToLocalTime() : DateTime.Now,
            EndTime = el.TryGetProperty("endTime", out var et) && et.ValueKind == JsonValueKind.String && DateTime.TryParse(et.GetString(), out var edt) ? edt.ToLocalTime() : null,
            InitialCash = el.TryGetProperty("initialCash", out var ic) ? ic.GetDecimal() : 0,
            TotalOrdersCount = el.TryGetProperty("totalOrdersCount", out var toc) ? toc.GetInt32() : 0,
            CashSalesAmount = el.TryGetProperty("cashSalesAmount", out var cs) ? cs.GetDecimal() : 0,
            QrSalesAmount = el.TryGetProperty("qrSalesAmount", out var qs) ? qs.GetDecimal() : 0,
            CardSalesAmount = el.TryGetProperty("cardSalesAmount", out var cds) ? cds.GetDecimal() : 0,
            TotalRevenue = el.TryGetProperty("totalRevenue", out var tr) ? tr.GetDecimal() : 0,
            ExpectedCash = el.TryGetProperty("expectedCash", out var ec) ? ec.GetDecimal() : 0,
            ActualCash = el.TryGetProperty("actualCash", out var ac) ? ac.GetDecimal() : 0,
            DifferenceAmount = el.TryGetProperty("differenceAmount", out var da) ? da.GetDecimal() : 0,
            DiscrepancyReason = el.TryGetProperty("discrepancyReason", out var dr) && dr.ValueKind == JsonValueKind.String ? dr.GetString() : null,
            Status = el.TryGetProperty("status", out var sts) ? sts.GetString() ?? "Open" : "Open"
        };
    }

    #endregion

    #region Import Receipts & Stock Audit

    public async Task<(string Message, List<SupplierOption> Suppliers)> GetSuppliersAsync()
    {
        try
        {
            using var req = CreateRequest(HttpMethod.Get, $"{BaseUrl}/api/v1/suppliers/dropdown");
            using var response = await _httpClient.SendAsync(req);
            var body = await response.Content.ReadAsStringAsync();
            if (!response.IsSuccessStatusCode)
                return (ExtractErrorMessage(body, (int)response.StatusCode), new());

            using var document = JsonDocument.Parse(body);
            var suppliers = document.RootElement.GetProperty("data").EnumerateArray()
                .Select(item => new SupplierOption(item.GetProperty("supplierId").GetInt32(),
                    item.GetProperty("supplierName").GetString() ?? ""))
                .ToList();
            return (suppliers.Count == 0 ? "Chưa có nhà cung cấp." : "", suppliers);
        }
        catch (Exception ex)
        {
            return ($"Không tải được nhà cung cấp: {ex.Message}", new());
        }
    }

    public async Task<(bool Success, string Message, List<ImportReceiptSummary> Items)> GetImportReceiptsAsync()
    {
        var list = new List<ImportReceiptSummary>();
        try
        {
            using var req = CreateRequest(HttpMethod.Get, $"{BaseUrl}/api/import-receipts?page=1&pageSize=20{ReportBranchFilter}");
            var res = await _httpClient.SendAsync(req);
            var body = await res.Content.ReadAsStringAsync();
            if (!res.IsSuccessStatusCode)
                return (false, ExtractErrorMessage(body, (int)res.StatusCode), list);

            using var doc = JsonDocument.Parse(body);
            if (doc.RootElement.TryGetProperty("data", out var data) && data.TryGetProperty("items", out var items) && items.ValueKind == JsonValueKind.Array)
            {
                foreach (var el in items.EnumerateArray())
                {
                    list.Add(new ImportReceiptSummary
                    {
                        ImportReceiptId = el.TryGetProperty("importReceiptId", out var id) ? id.GetInt32() : 0,
                        ReceiptCode = el.TryGetProperty("receiptCode", out var rc) ? rc.GetString() ?? "" : "",
                        SupplierName = el.TryGetProperty("supplier", out var supplier) && supplier.ValueKind == JsonValueKind.Object
                            && supplier.TryGetProperty("supplierName", out var sn) ? sn.GetString() ?? "" : "",
                        Status = el.TryGetProperty("status", out var st) ? st.ToString() : "",
                        CreatedAt = el.TryGetProperty("importDate", out var ca) && DateTime.TryParse(ca.GetString(), out var dt) ? dt.ToLocalTime() : default
                    });
                }
            }
            return (true, "OK", list);
        }
        catch (Exception ex)
        {
            return (false, $"Lỗi tải đơn nhập hàng: {ex.Message}", list);
        }
    }

    public async Task<(bool Success, string Message, int ReceiptId)> SubmitImportItemsAsync(int supplierId, string note, List<ImportScanItem> items)
    {
        int receiptId = 0;
        try
        {
            using var createReq = CreateRequest(HttpMethod.Post, $"{BaseUrl}/api/import-receipts", new
            {
                supplierId,
                branchId = AuthService.CurrentUser.BranchId ?? 1,
                note = note
            });
            var createRes = await _httpClient.SendAsync(createReq);
            var createBody = await createRes.Content.ReadAsStringAsync();
            if (!createRes.IsSuccessStatusCode)
                return (false, ExtractErrorMessage(createBody, (int)createRes.StatusCode), 0);

            using (var doc = JsonDocument.Parse(createBody))
            {
                if (doc.RootElement.TryGetProperty("data", out var data) && data.TryGetProperty("importReceiptId", out var idProp))
                    receiptId = idProp.GetInt32();
            }

            if (receiptId <= 0)
                return (false, "Không nhận được mã phiếu nhập từ máy chủ.", 0);

            foreach (var item in items.Where(x => x.ScannedQty > 0))
            {
                using var detailReq = CreateRequest(HttpMethod.Post, $"{BaseUrl}/api/import-receipts/{receiptId}/details", new
                {
                    productId = item.ProductId,
                    quantity = item.ScannedQty,
                    costPrice = item.CostPrice,
                    expiryDate = item.ExpiryDate is DateTime date ? DateOnly.FromDateTime(date) : (DateOnly?)null
                });
                var detailRes = await _httpClient.SendAsync(detailReq);
                if (!detailRes.IsSuccessStatusCode)
                {
                    var dBody = await detailRes.Content.ReadAsStringAsync();
                    return (false, $"Lỗi thêm sản phẩm {item.ProductName}: {ExtractErrorMessage(dBody, (int)detailRes.StatusCode)}", receiptId);
                }
            }

            using var confirmReq = CreateRequest(HttpMethod.Post, $"{BaseUrl}/api/import-receipts/{receiptId}/confirm");
            var confirmRes = await _httpClient.SendAsync(confirmReq);
            var confirmBody = await confirmRes.Content.ReadAsStringAsync();
            if (!confirmRes.IsSuccessStatusCode)
                return (false, ExtractErrorMessage(confirmBody, (int)confirmRes.StatusCode), receiptId);

            return (true, $"Đã xác nhận phiếu nhập #{receiptId} và cập nhật tồn kho thành công!", receiptId);
        }
        catch (Exception ex)
        {
            return (false, $"Lỗi xác nhận nhập kho: {ex.Message}", receiptId);
        }
    }

    public async Task<(bool Success, string Message, List<StockAuditSummary> Items)> GetStockAuditsAsync()
    {
        var list = new List<StockAuditSummary>();
        try
        {
            using var req = CreateRequest(HttpMethod.Get, $"{BaseUrl}/api/stock-audit");
            var res = await _httpClient.SendAsync(req);
            var body = await res.Content.ReadAsStringAsync();
            if (!res.IsSuccessStatusCode)
                return (false, ExtractErrorMessage(body, (int)res.StatusCode), list);

            using var doc = JsonDocument.Parse(body);
            if (doc.RootElement.ValueKind == JsonValueKind.Array)
            {
                foreach (var el in doc.RootElement.EnumerateArray())
                    list.Add(ParseAuditSummary(el));
            }
            return (true, "OK", list);
        }
        catch (Exception ex)
        {
            return (false, $"Lỗi tải danh sách kiểm kê: {ex.Message}", list);
        }
    }

    public async Task<(bool Success, string Message, StockAuditSummary? Audit, List<StockAuditDetailRow> Details)> CreateStockAuditAsync(string zone, string notes)
    {
        try
        {
            using var req = CreateRequest(HttpMethod.Post, $"{BaseUrl}/api/stock-audit", new
            {
                createdBy = AuthService.CurrentUser.FullName,
                zone = zone,
                notes = notes
            });
            var res = await _httpClient.SendAsync(req);
            var body = await res.Content.ReadAsStringAsync();
            if (!res.IsSuccessStatusCode)
                return (false, ExtractErrorMessage(body, (int)res.StatusCode), null, new());

            using var doc = JsonDocument.Parse(body);
            var (audit, details) = ParseAuditFull(doc.RootElement);
            return (true, "Đã tạo phiên kiểm kê mới!", audit, details);
        }
        catch (Exception ex)
        {
            return (false, $"Lỗi tạo phiên kiểm kê: {ex.Message}", null, new());
        }
    }

    public async Task<(bool Success, string Message, StockAuditSummary? Audit, List<StockAuditDetailRow> Details)> GetStockAuditByIdAsync(Guid auditId)
    {
        try
        {
            using var req = CreateRequest(HttpMethod.Get, $"{BaseUrl}/api/stock-audit/{auditId}");
            var res = await _httpClient.SendAsync(req);
            var body = await res.Content.ReadAsStringAsync();
            if (!res.IsSuccessStatusCode)
                return (false, ExtractErrorMessage(body, (int)res.StatusCode), null, new());

            using var doc = JsonDocument.Parse(body);
            var (audit, details) = ParseAuditFull(doc.RootElement);
            return (true, "OK", audit, details);
        }
        catch (Exception ex)
        {
            return (false, $"Lỗi tải chi tiết kiểm kê: {ex.Message}", null, new());
        }
    }

    public async Task<(bool Success, string Message, StockAuditSummary? Audit, List<StockAuditDetailRow> Details)> SaveAuditDetailAsync(
        Guid auditId, string barcode, int actualQty, string? lossReason, string? notes = null)
    {
        try
        {
            using var req = CreateRequest(HttpMethod.Post, $"{BaseUrl}/api/stock-audit/{auditId}/details", new
            {
                barcode = barcode,
                actualQty = actualQty,
                lossReason = lossReason,
                notes = notes
            });
            var res = await _httpClient.SendAsync(req);
            var body = await res.Content.ReadAsStringAsync();
            if (!res.IsSuccessStatusCode)
                return (false, ExtractErrorMessage(body, (int)res.StatusCode), null, new());

            using var doc = JsonDocument.Parse(body);
            var (audit, details) = ParseAuditFull(doc.RootElement);
            return (true, "Đã cập nhật kiểm đếm!", audit, details);
        }
        catch (Exception ex)
        {
            return (false, $"Lỗi lưu chi tiết kiểm kê: {ex.Message}", null, new());
        }
    }

    public async Task<(bool Success, string Message, StockAuditSummary? Audit, List<StockAuditDetailRow> Details)> DeleteAuditDetailAsync(Guid auditId, string barcode)
    {
        try
        {
            using var req = CreateRequest(HttpMethod.Delete, $"{BaseUrl}/api/stock-audit/{auditId}/details/{Uri.EscapeDataString(barcode)}");
            var res = await _httpClient.SendAsync(req);
            var body = await res.Content.ReadAsStringAsync();
            if (!res.IsSuccessStatusCode)
                return (false, ExtractErrorMessage(body, (int)res.StatusCode), null, new());

            using var doc = JsonDocument.Parse(body);
            var (audit, details) = ParseAuditFull(doc.RootElement);
            return (true, "Đã xóa dòng kiểm kê!", audit, details);
        }
        catch (Exception ex)
        {
            return (false, $"Lỗi xóa dòng kiểm kê: {ex.Message}", null, new());
        }
    }

    public async Task<(bool Success, string Message, StockAuditSummary? Audit, List<StockAuditDetailRow> Details)> CompleteStockAuditAsync(Guid auditId)
    {
        try
        {
            using var req = CreateRequest(HttpMethod.Post, $"{BaseUrl}/api/stock-audit/{auditId}/complete");
            var res = await _httpClient.SendAsync(req);
            var body = await res.Content.ReadAsStringAsync();
            if (!res.IsSuccessStatusCode)
                return (false, ExtractErrorMessage(body, (int)res.StatusCode), null, new());

            using var doc = JsonDocument.Parse(body);
            var (audit, details) = ParseAuditFull(doc.RootElement);
            return (true, "Đã hoàn tất phiên kiểm kê!", audit, details);
        }
        catch (Exception ex)
        {
            return (false, $"Lỗi hoàn tất kiểm kê: {ex.Message}", null, new());
        }
    }

    public async Task<(bool Success, string Message, StockAuditSummary? Audit, List<StockAuditDetailRow> Details)> ReconcileStockAuditAsync(Guid auditId, string? notes = null)
    {
        try
        {
            using var req = CreateRequest(HttpMethod.Post, $"{BaseUrl}/api/stock-audit/{auditId}/reconcile", new
            {
                reconciledBy = AuthService.CurrentUser.FullName,
                notes = notes
            });
            var res = await _httpClient.SendAsync(req);
            var body = await res.Content.ReadAsStringAsync();
            if (!res.IsSuccessStatusCode)
                return (false, ExtractErrorMessage(body, (int)res.StatusCode), null, new());

            using var doc = JsonDocument.Parse(body);
            var (audit, details) = ParseAuditFull(doc.RootElement);
            return (true, "Đã đối soát & cân bằng tồn kho thành công!", audit, details);
        }
        catch (Exception ex)
        {
            return (false, $"Lỗi đối soát kiểm kê: {ex.Message}", null, new());
        }
    }

    private static StockAuditSummary ParseAuditSummary(JsonElement el)
    {
        Guid id = el.TryGetProperty("id", out var idP) && Guid.TryParse(idP.GetString(), out var g1) ? g1
                : el.TryGetProperty("auditId", out var aid) && Guid.TryParse(aid.GetString(), out var g2) ? g2 : Guid.Empty;
        return new StockAuditSummary
        {
            AuditId = id,
            AuditCode = el.TryGetProperty("auditCode", out var ac) ? ac.GetString() ?? "" : $"KK-{id.ToString()[..6].ToUpper()}",
            Zone = el.TryGetProperty("zone", out var z) ? z.GetString() ?? "Toàn kho" : "Toàn kho",
            Status = el.TryGetProperty("status", out var s) ? s.GetString() ?? "Draft" : "Draft",
            CreatedBy = el.TryGetProperty("createdBy", out var cb) ? cb.GetString() ?? "" : "",
            CreatedAt = el.TryGetProperty("createdAt", out var ca) && DateTime.TryParse(ca.GetString(), out var dt) ? dt : DateTime.Now,
            TotalItems = el.TryGetProperty("totalItems", out var ti) ? ti.GetInt32() : 0,
            DiffItems = el.TryGetProperty("diffItems", out var di) ? di.GetInt32() : 0
        };
    }

    private static (StockAuditSummary Audit, List<StockAuditDetailRow> Details) ParseAuditFull(JsonElement el)
    {
        var summary = ParseAuditSummary(el);
        var details = new List<StockAuditDetailRow>();
        if (el.TryGetProperty("details", out var arr) && arr.ValueKind == JsonValueKind.Array)
        {
            foreach (var d in arr.EnumerateArray())
            {
                details.Add(new StockAuditDetailRow
                {
                    ProductId = d.TryGetProperty("productId", out var pi) ? pi.GetInt32() : 0,
                    Barcode = d.TryGetProperty("barcode", out var bc) ? bc.GetString() ?? "" : "",
                    ProductName = d.TryGetProperty("productName", out var pn) ? pn.GetString() ?? "" : "",
                    SystemQty = d.TryGetProperty("systemQty", out var sq) ? sq.GetInt32() : 0,
                    ActualQty = d.TryGetProperty("actualQty", out var aq) ? aq.GetInt32() : 0,
                    UnitPrice = d.TryGetProperty("unitPrice", out var up) ? up.GetDecimal() : 0,
                    LossReason = d.TryGetProperty("lossReason", out var lr) && lr.ValueKind == JsonValueKind.String ? lr.GetString() ?? "" : "",
                    Notes = d.TryGetProperty("notes", out var nt) && nt.ValueKind == JsonValueKind.String ? nt.GetString() ?? "" : ""
                });
            }
        }
        return (summary, details);
    }

    #endregion

    #region Dashboard & AI

    public async Task<(string TodayRevenue, string TodayOrders, string TotalCustomers, string WarningCount, string AiAnalysis)?> GetDashboardSummaryAsync()
    {
        try
        {
            using var req = CreateRequest(HttpMethod.Get, $"{BaseUrl}/api/dashboard/summary");
            var res = await _httpClient.SendAsync(req);
            if (res.IsSuccessStatusCode)
            {
                var content = await res.Content.ReadAsStringAsync();
                using var doc = JsonDocument.Parse(content);
                var root = doc.RootElement;
                if (root.TryGetProperty("data", out var data))
                {
                    string rev = data.TryGetProperty("todayRevenue", out var r) ? r.GetString() ?? "0 đ" : "0 đ";
                    string ord = data.TryGetProperty("todayOrders", out var o) ? o.GetString() ?? "0 đơn" : "0 đơn";
                    string cus = data.TryGetProperty("totalCustomers", out var c) ? c.GetString() ?? "0" : "0";
                    string warn = data.TryGetProperty("warningCount", out var w) ? w.GetString() ?? "0" : "0";
                    string ai = data.TryGetProperty("aiAnalysis", out var a) ? a.GetString() ?? "" : "";
                    return (rev, ord, cus, warn, ai);
                }
            }
        }
        catch { }

        return null;
    }

    public async Task<(bool Success, string Message, string Content)> RunAiEndpointAsync(string endpoint, object payload, CancellationToken ct = default)
    {
        try
        {
            using var req = CreateRequest(HttpMethod.Post, $"{BaseUrl}{endpoint}", payload);
            var res = await _aiHttpClient.SendAsync(req, ct);
            var body = await res.Content.ReadAsStringAsync(ct);
            if (!res.IsSuccessStatusCode)
                return (false, ExtractErrorMessage(body, (int)res.StatusCode), "");

            using var doc = JsonDocument.Parse(body);
            if (doc.RootElement.TryGetProperty("data", out var data))
            {
                if (data.TryGetProperty("answer", out var ans) && ans.ValueKind == JsonValueKind.String)
                    return (true, "Phân tích hoàn tất.", ans.GetString() ?? "");
                if (data.TryGetProperty("content", out var cnt) && cnt.ValueKind == JsonValueKind.String)
                    return (true, "Phân tích hoàn tất.", cnt.GetString() ?? "");
                if (data.TryGetProperty("summary", out var sum) && sum.ValueKind == JsonValueKind.String)
                    return (true, "Phân tích hoàn tất.", sum.GetString() ?? "");
                return (true, "Phân tích hoàn tất.", JsonSerializer.Serialize(data, new JsonSerializerOptions { WriteIndented = true }));
            }
            return (true, "Phân tích hoàn tất.", body);
        }
        catch (OperationCanceledException)
        {
            return (false, "Đã hủy yêu cầu phân tích AI.", "");
        }
        catch (Exception ex)
        {
            return (false, $"Lỗi gọi Trợ lý AI: {ex.Message}", "");
        }
    }

    #endregion
}
