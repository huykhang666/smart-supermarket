using System.Globalization;
using System.Net.Http.Headers;

namespace Desktop;

internal static class WinFormsApi
{
    internal static async Task<HttpResponseMessage> GetAsync(HttpClient client, string url)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, url);
        if (!string.IsNullOrWhiteSpace(CurrentSession.Token))
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", CurrentSession.Token);
        return await client.SendAsync(request);
    }

    internal static string FormatExpiryDate(string? value)
    {
        if (DateOnly.TryParseExact(value, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date))
            return date.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);

        return DateTimeOffset.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var timestamp)
            ? timestamp.ToOffset(TimeSpan.FromHours(7)).ToString("dd/MM/yyyy", CultureInfo.InvariantCulture)
            : value ?? "";
    }
}
