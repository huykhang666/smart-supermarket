using System;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;

namespace SmartSupermarket.Backend.Infrastructure.External.AI;

public class GeminiService : ILlmClient
{
    private readonly HttpClient _httpClient;
    private readonly IConfiguration _configuration;
    private readonly string _apiKey;
    private readonly string _model;

    public string ProviderName => "Gemini";

    public GeminiService(HttpClient httpClient, IConfiguration configuration)
    {
        _httpClient = httpClient;
        _httpClient.Timeout = TimeSpan.FromSeconds(60);
        _configuration = configuration;
        var environmentApiKey = Environment.GetEnvironmentVariable("GEMINI_API_KEY");
        _apiKey = string.IsNullOrWhiteSpace(environmentApiKey) ? configuration["Gemini:ApiKey"] ?? string.Empty : environmentApiKey;
        var environmentModel = Environment.GetEnvironmentVariable("GEMINI_MODEL");
        var modelConfig = string.IsNullOrWhiteSpace(environmentModel) ? configuration["Gemini:Model"] : environmentModel;
        _model = string.IsNullOrWhiteSpace(modelConfig) ? "gemini-2.5-flash" : modelConfig;
    }

    public async Task<string> GenerateAsync(string prompt, CancellationToken cancellationToken = default)
    {
        return await GenerateAsync(prompt, null, false, cancellationToken);
    }

    public async Task<string> GenerateAsync(
        string prompt,
        string? systemInstruction = null,
        bool requireJson = false,
        CancellationToken cancellationToken = default)
    {
        string? geminiError = null;
        if (!string.IsNullOrWhiteSpace(_apiKey))
        {
            try
            {
                var geminiResult = await CallGeminiAsync(prompt, systemInstruction, requireJson, cancellationToken);
                if (!string.IsNullOrWhiteSpace(geminiResult) && !geminiResult.StartsWith("[Lỗi"))
                {
                    return geminiResult;
                }
                geminiError = geminiResult;
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                geminiError = ex.Message;
            }
        }

        var environmentGroqKey = Environment.GetEnvironmentVariable("GROQ_API_KEY");
        var groqKey = string.IsNullOrWhiteSpace(environmentGroqKey) ? _configuration["Groq:ApiKey"] : environmentGroqKey;
        string? groqError = null;
        if (!string.IsNullOrWhiteSpace(groqKey))
        {
            try
            {
                var groqResult = await CallGroqAsync(prompt, systemInstruction, requireJson, groqKey, cancellationToken);
                if (!string.IsNullOrWhiteSpace(groqResult) && !groqResult.StartsWith("[Lỗi Groq API:", StringComparison.Ordinal))
                {
                    return groqResult;
                }
                groqError = string.IsNullOrWhiteSpace(groqResult) ? "Groq trả về nội dung rỗng." : groqResult;
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                groqError = ex.Message;
            }
        }

        if (string.IsNullOrWhiteSpace(_apiKey) && string.IsNullOrWhiteSpace(groqKey))
        {
            throw new InvalidOperationException("Chưa cấu hình nhà cung cấp AI. Hãy đặt Gemini:ApiKey hoặc Groq:ApiKey trong Backend/appsettings.json.");
        }

        if (!string.IsNullOrWhiteSpace(geminiError))
            throw new InvalidOperationException(ExplainProviderError("Gemini", geminiError, groqError));
        if (!string.IsNullOrWhiteSpace(groqError))
            throw new InvalidOperationException(ExplainProviderError("Groq", groqError, null));

        throw new InvalidOperationException("Nhà cung cấp AI đã cấu hình nhưng không trả nội dung. Kiểm tra API key và model trong log backend.");
    }

    private static string ExplainProviderError(string provider, string rawError, string? fallbackError)
    {
        if (provider == "Gemini" && rawError.Contains("free tier is not available for this project", StringComparison.OrdinalIgnoreCase))
            return "Gemini từ chối yêu cầu (403): project của API key chưa được cấp Gemini API free tier. Bật billing hoặc chọn/tạo project được Gemini API hỗ trợ trong Google AI Studio, rồi tạo key mới."
                + (string.IsNullOrWhiteSpace(fallbackError) ? string.Empty : $"\nLỗi Groq fallback: {LimitError(fallbackError)}");

        if (provider == "Gemini" && rawError.Contains("API key not valid", StringComparison.OrdinalIgnoreCase))
            return "Gemini từ chối API key. Kiểm tra key trong Google AI Studio và cập nhật GEMINI_API_KEY hoặc Gemini:ApiKey.";

        string message = LimitError(rawError);
        return $"{provider} không xử lý được yêu cầu: {message}";
    }

    private static string LimitError(string error) => error.Length > 1200 ? error[..1200] + "…" : error;

    private async Task<string> CallGeminiAsync(
        string prompt,
        string? systemInstruction,
        bool requireJson,
        CancellationToken cancellationToken)
    {
        string fullPrompt = string.IsNullOrWhiteSpace(systemInstruction)
            ? prompt
            : $"[CHỈ DẪN HỆ THỐNG]:\n{systemInstruction}\n\n[YÊU CẦU NGƯỜI DÙNG]:\n{prompt}";

        var requestBody = new
        {
            contents = new[]
            {
                new
                {
                    parts = new[] { new { text = fullPrompt } }
                }
            },
            generationConfig = new
            {
                temperature = 0.7,
                maxOutputTokens = 2048,
                response_mime_type = requireJson ? "application/json" : "text/plain"
            }
        };

        var json = JsonSerializer.Serialize(requestBody);
        var content = new StringContent(json, Encoding.UTF8, "application/json");
        var url = $"https://generativelanguage.googleapis.com/v1beta/models/{_model}:generateContent?key={_apiKey}";

        try
        {
            var response = await _httpClient.PostAsync(url, content, cancellationToken);

            if (response.StatusCode == System.Net.HttpStatusCode.NotFound)
            {
                var fallbackUrl = $"https://generativelanguage.googleapis.com/v1beta/models/gemini-2.0-flash:generateContent?key={_apiKey}";
                response = await _httpClient.PostAsync(fallbackUrl, content, cancellationToken);
                if (response.StatusCode == System.Net.HttpStatusCode.NotFound)
                {
                    fallbackUrl = $"https://generativelanguage.googleapis.com/v1beta/models/gemini-1.5-flash:generateContent?key={_apiKey}";
                    response = await _httpClient.PostAsync(fallbackUrl, content, cancellationToken);
                }
            }

            var responseBody = await response.Content.ReadAsStringAsync(cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                return $"[Lỗi Gemini API: {response.StatusCode}] {responseBody}";
            }

            using var doc = JsonDocument.Parse(responseBody);
            return doc.RootElement
                .GetProperty("candidates")[0]
                .GetProperty("content")
                .GetProperty("parts")[0]
                .GetProperty("text")
                .GetString() ?? "[Không có phản hồi từ Gemini]";
        }
        catch (Exception ex)
        {
            return $"[Lỗi kết nối Gemini API]: {ex.Message}";
        }
    }

    private async Task<string> CallGroqAsync(
        string prompt,
        string? systemInstruction,
        bool requireJson,
        string apiKey,
        CancellationToken cancellationToken)
    {
        var messages = new System.Collections.Generic.List<object>();
        if (!string.IsNullOrWhiteSpace(systemInstruction))
        {
            messages.Add(new { role = "system", content = systemInstruction });
        }
        messages.Add(new { role = "user", content = prompt });

        var environmentModel = Environment.GetEnvironmentVariable("GROQ_MODEL");
        var configuredModel = string.IsNullOrWhiteSpace(environmentModel) ? _configuration["Groq:Model"] : environmentModel;
        var requestPayload = new System.Collections.Generic.Dictionary<string, object>
        {
            ["model"] = string.IsNullOrWhiteSpace(configuredModel) ? "openai/gpt-oss-20b" : configuredModel,
            ["messages"] = messages,
            ["temperature"] = 0.5,
            ["max_completion_tokens"] = 4096
        };

        if (((string)requestPayload["model"]).StartsWith("openai/gpt-oss-", StringComparison.OrdinalIgnoreCase))
            requestPayload["reasoning_effort"] = "low";

        if (requireJson)
        {
            requestPayload["response_format"] = new { type = "json_object" };
        }

        var requestJson = JsonSerializer.Serialize(requestPayload);
        using var requestMessage = new HttpRequestMessage(HttpMethod.Post, "https://api.groq.com/openai/v1/chat/completions")
        {
            Content = new StringContent(requestJson, Encoding.UTF8, "application/json")
        };
        requestMessage.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", apiKey);

        var response = await _httpClient.SendAsync(requestMessage, cancellationToken);
        var responseBody = await response.Content.ReadAsStringAsync(cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            return $"[Lỗi Groq API: {response.StatusCode}] {responseBody}";
        }

        using var doc = JsonDocument.Parse(responseBody);
        var choice = doc.RootElement.GetProperty("choices")[0];
        var content = choice.GetProperty("message").GetProperty("content").GetString();
        if (!string.IsNullOrWhiteSpace(content))
            return content;

        string finishReason = choice.TryGetProperty("finish_reason", out var finish)
            ? finish.GetString() ?? "unknown"
            : "unknown";
        int completionTokens = doc.RootElement.TryGetProperty("usage", out var usage) &&
                               usage.TryGetProperty("completion_tokens", out var tokens) && tokens.TryGetInt32(out int count)
            ? count
            : 0;
        return $"[Lỗi Groq API: phản hồi không có nội dung; finish_reason={finishReason}; completion_tokens={completionTokens}]";
    }
}
