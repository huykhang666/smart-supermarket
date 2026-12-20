using System.Text.Json;

namespace Desktop.Services;

/// <summary>Small environment-overridable settings reader for the WinForms client.</summary>
public static class DesktopConfiguration
{
    private static readonly Lazy<JsonDocument?> Settings = new(LoadSettings);

    public static string ApiBaseUrl => Read("SMART_SUPERMARKET_API_URL", "Api:BaseUrl", "http://localhost:5137").TrimEnd('/');

    public static string? PaymentSqlConnectionString =>
        Environment.GetEnvironmentVariable("SMART_SUPERMARKET_SQL_CONNECTION") ?? Read("", "PaymentDatabase:ConnectionString", "");

    private static string Read(string environmentVariable, string jsonPath, string fallback)
    {
        if (!string.IsNullOrWhiteSpace(environmentVariable))
        {
            var value = Environment.GetEnvironmentVariable(environmentVariable);
            if (!string.IsNullOrWhiteSpace(value)) return value;
        }

        var current = Settings.Value?.RootElement;
        if (current.HasValue)
        {
            foreach (var segment in jsonPath.Split(':'))
            {
                if (!current.Value.TryGetProperty(segment, out var next)) return fallback;
                current = next;
            }
            if (current.Value.ValueKind == JsonValueKind.String)
                return current.Value.GetString() ?? fallback;
        }
        return fallback;
    }

    private static JsonDocument? LoadSettings()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "appsettings.json");
        if (!File.Exists(path)) return null;
        try { return JsonDocument.Parse(File.ReadAllText(path)); }
        catch { return null; }
    }
}
