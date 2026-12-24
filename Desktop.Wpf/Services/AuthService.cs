using System;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

namespace SmartSupermarket.POS.Services;

public class UserSession
{
    public int UserId { get; set; }
    public int? BranchId { get; set; }
    public string Username { get; set; } = "";
    public string FullName { get; set; } = "";
    public string Role { get; set; } = "";
    public string? Token { get; set; }
}

public class AuthService
{
    private readonly HttpClient _httpClient = new() { Timeout = TimeSpan.FromSeconds(5) };
    public static UserSession CurrentUser { get; private set; } = new();

    public static bool CanManage => CurrentUser.Role is "Admin" or "Manager";

    public static void ClearSession() => CurrentUser = new();

    public async Task<(bool Success, string Message, string Role)> LoginAsync(string identifier, string password)
    {
        ClearSession();
        try
        {
            var baseUrl = AppSettingsService.Current.ApiBaseUrl?.Trim().TrimEnd('/');
            if (string.IsNullOrWhiteSpace(baseUrl))
                baseUrl = "http://localhost:5137";

            var json = JsonSerializer.Serialize(new { identifier = identifier.Trim(), password });
            using var content = new StringContent(json, Encoding.UTF8, "application/json");
            using var response = await _httpClient.PostAsync($"{baseUrl}/api/auth/login", content);
            var body = await response.Content.ReadAsStringAsync();
            if (!response.IsSuccessStatusCode)
                return (false, ApiService.ExtractErrorMessage(body, (int)response.StatusCode), "");

            using var document = JsonDocument.Parse(body);
            var data = document.RootElement.GetProperty("data");
            var token = data.GetProperty("token").GetString();
            var role = data.GetProperty("role").GetString();
            var userId = data.GetProperty("userId").GetInt32();
            if (string.IsNullOrWhiteSpace(token) || string.IsNullOrWhiteSpace(role) || userId <= 0)
                return (false, "Máy chủ không trả về phiên đăng nhập hợp lệ.", "");

            if (role is not ("Admin" or "Manager" or "Staff"))
                return (false, "Tài khoản này không có quyền truy cập trạm POS.", "");

            var username = data.GetProperty("username").GetString() ?? identifier;
            CurrentUser = new UserSession
            {
                UserId = userId,
                Username = username,
                FullName = data.GetProperty("fullName").GetString() ?? username,
                Role = role,
                Token = token,
                BranchId = data.TryGetProperty("branchId", out var branch) && branch.ValueKind == JsonValueKind.Number && branch.TryGetInt32(out var id) ? id : null
            };

            return (true, $"Chào mừng {CurrentUser.FullName}!", role);
        }
        catch (HttpRequestException)
        {
            return (false, "Không thể kết nối máy chủ đăng nhập.", "");
        }
        catch (TaskCanceledException)
        {
            return (false, "Máy chủ đăng nhập phản hồi quá chậm.", "");
        }
        catch (Exception ex) when (ex is JsonException or InvalidOperationException or System.Collections.Generic.KeyNotFoundException or FormatException)
        {
            return (false, "Phản hồi đăng nhập từ máy chủ không hợp lệ.", "");
        }
    }
}
