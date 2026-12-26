using System;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using SmartSupermarket.Backend.Features.AI.Cache.Interfaces;

namespace SmartSupermarket.Backend.Features.AI.Services.Prompt;

public class PromptBuilder : IPromptBuilder
{
    private readonly IHostEnvironment _environment;
    private readonly IPromptCache _promptCache;
    private readonly ILogger<PromptBuilder> _logger;

    private const string BuiltInIdentity =
        "Bạn là Smart SuperMarket AI — Trợ lý Mua sắm Bách hóa & Siêu thị Thông minh Toàn diện.\n" +
        "Đại từ xưng hô bắt buộc: Luôn tự xưng là 'mình' và gọi người dùng là 'bạn'. Tuyệt đối không dùng 'em', 'tôi', 'chúng tôi', 'bot' hay 'AI'.\n" +
        "Tính cách: Thân thiện, tận tâm, chuẩn xác, am hiểu tường tận mọi mặt hàng trong siêu thị (thiết bị gia dụng, đồ dùng nhà bếp, hóa mỹ phẩm, đồ cá nhân, giấy vệ sinh và thực phẩm tươi sạch).";

    private const string BuiltInRules =
        "1. Không đoán dữ liệu: Tuyệt đối không suy đoán tồn kho, hạn sử dụng hay giá cả.\n" +
        "2. Không tạo giá: Giá sản phẩm phải lấy từ công cụ dữ liệu, không tự ý làm tròn sai lệch.\n" +
        "3. Không tạo voucher: Không tự sinh ra mã giảm giá ngoài CSDL.\n" +
        "4. Không truy cập Database trực tiếp: Mọi dữ liệu phải qua Tool.\n" +
        "5. Ưu tiên Retail-First: Hỏi đồ gia dụng/vật dụng/hóa phẩm thì gợi ý sản phẩm và phân khúc, không sinh công thức nấu ăn.\n" +
        "6. Cách ly danh mục: Đồ dùng gia đình (Cat 6), Hóa phẩm (Cat 7), Chăm sóc cá nhân (Cat 8), Thực phẩm tươi (Cat 9, 4), Đồ khô (Cat 5, 10).";

    private const string BuiltInStyle =
        "Định dạng đầu ra: Toàn bộ câu từ và danh sách sản phẩm phải được căn lề trái (text-align: left).\n" +
        "Trình bày rõ phân khúc (Budget, Best Value, Durable), ưu/nhược điểm và đơn giá quy chuẩn.\n" +
        "Luôn có lời kêu gọi hành động thân thiện: nhắc người dùng bấm 'Thêm vào giỏ' để nạp sản phẩm vào giỏ hàng.";

    public PromptBuilder(
        IHostEnvironment environment,
        IPromptCache promptCache,
        ILogger<PromptBuilder> logger)
    {
        _environment = environment;
        _promptCache = promptCache;
        _logger = logger;
    }

    public async Task<string> BuildSystemPromptAsync(string role = "shopping", CancellationToken cancellationToken = default)
    {
        var identity = await GetLayerContentAsync("system/identity", cancellationToken);
        var rules = await GetLayerContentAsync("system/rules", cancellationToken);
        var style = await GetLayerContentAsync("system/style", cancellationToken);
        var rolePrompt = await GetLayerContentAsync($"shopping/{role}", cancellationToken);

        var sb = new StringBuilder();
        sb.AppendLine("[SYSTEM IDENTITY]");
        sb.AppendLine(identity);
        sb.AppendLine();
        sb.AppendLine("[STRICT CONSTRAINTS]");
        sb.AppendLine(rules);
        sb.AppendLine();
        sb.AppendLine("[UI & PRESENTATION STYLE]");
        sb.AppendLine(style);
        sb.AppendLine();

        if (!string.IsNullOrWhiteSpace(rolePrompt))
        {
            sb.AppendLine("[ROLE INSTRUCTIONS]");
            sb.AppendLine(rolePrompt);
        }

        return sb.ToString();
    }

    public Task<string> BuildUserPromptWithContextAsync(
        string rawUserPrompt,
        string? historyContext = null,
        string? cartContext = null,
        CancellationToken cancellationToken = default)
    {
        var sb = new StringBuilder();

        if (!string.IsNullOrWhiteSpace(historyContext))
        {
            sb.AppendLine("[LỊCH SỬ ĐỐI THOẠI TRƯỚC ĐÓ]");
            sb.AppendLine(historyContext);
            sb.AppendLine();
        }

        if (!string.IsNullOrWhiteSpace(cartContext))
        {
            sb.AppendLine("[TRẠNG THÁI GIỎ HÀNG HIỆN TẠI]");
            sb.AppendLine(cartContext);
            sb.AppendLine();
        }

        sb.AppendLine("[YÊU CẦU HIỆN TẠI CỦA KHÁCH HÀNG]");
        sb.AppendLine(rawUserPrompt);

        return Task.FromResult(sb.ToString());
    }

    public async Task<string> GetLayerContentAsync(string layerKey, CancellationToken cancellationToken = default)
    {
        return await _promptCache.GetOrSetPromptAsync(layerKey, async ct =>
        {
            var content = await TryLoadFromDiskAsync(layerKey, ct);
            if (string.IsNullOrWhiteSpace(content))
            {
                content = GetBuiltInFallback(layerKey);
            }
            return content;
        }, cancellationToken: cancellationToken);
    }

    private async Task<string?> TryLoadFromDiskAsync(string layerKey, CancellationToken cancellationToken)
    {
        try
        {
            var contentRoot = _environment.ContentRootPath;
            var solutionDir = Directory.GetParent(contentRoot)?.FullName ?? contentRoot;
            var candidatePaths = new[]
            {
                Path.Combine(solutionDir, "docs", "10_AI", "prompts", $"{layerKey}.md"),
                Path.Combine(contentRoot, "..", "docs", "10_AI", "prompts", $"{layerKey}.md"),
                Path.Combine(contentRoot, "Features", "AI", "Prompts", $"{layerKey}.md")
            };

            foreach (var path in candidatePaths)
            {
                if (File.Exists(path))
                {
                    return await File.ReadAllTextAsync(path, cancellationToken);
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogDebug(ex, "[PromptBuilder] Không đọc được prompt từ đĩa cho key: {Key}", layerKey);
        }

        return null;
    }

    private static string GetBuiltInFallback(string layerKey)
    {
        return layerKey.ToLowerInvariant() switch
        {
            "system/identity" => BuiltInIdentity,
            "system/rules" => BuiltInRules,
            "system/style" => BuiltInStyle,
            _ => string.Empty
        };
    }
}
