using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using SmartSupermarket.Backend.Features.AI.Agents.Common;
using SmartSupermarket.Backend.Features.AI.Dispatcher;
using SmartSupermarket.Backend.Features.AI.DTOs.Common;
using SmartSupermarket.Backend.Features.AI.DTOs.Responses;
using SmartSupermarket.Backend.Features.AI.Services.Prompt;
using SmartSupermarket.Backend.Infrastructure.External.AI.Gateway;

namespace SmartSupermarket.Backend.Features.AI.Agents;

public class RecipeAgent : BaseAgent
{
    public override string AgentName => "RecipeAgent";
    public override string Role => "Chuyên viên tư vấn quầy thực phẩm tươi sống & bách hóa";

    public RecipeAgent(
        ILLMGateway llmGateway,
        IToolDispatcher toolDispatcher,
        IPromptBuilder promptBuilder,
        ILogger<RecipeAgent> logger)
        : base(llmGateway, toolDispatcher, promptBuilder, logger)
    {
    }

    protected override async Task<AgentResultDto> ProcessInternalAsync(
        AgentContextDto context,
        CancellationToken cancellationToken)
    {
        var rawPrompt = context.UserPrompt?.Trim() ?? string.Empty;
        var dishName = ExtractDishName(rawPrompt);
        int servings = context.Servings > 0 ? context.Servings : 2;

        _logger.LogInformation("[RecipeAgent] Tra cứu công thức cho món '{DishName}' ({Servings} người)", dishName, servings);

        // 1. Gọi RecipeTool lấy nguyên liệu & mẹo nấu ăn song song qua ToolDispatcher
        var ingredientsTask = CallToolAsync<List<MealIngredientItemDto>>(
            "RecipeTool.GetIngredients",
            new Dictionary<string, object>
            {
                ["dishName"] = dishName,
                ["servings"] = servings
            },
            cancellationToken);

        var tipsTask = CallToolAsync<string>(
            "RecipeTool.GetCookingTips",
            new Dictionary<string, object> { ["dishName"] = dishName },
            cancellationToken);

        await Task.WhenAll(ingredientsTask, tipsTask);

        var ingredients = ingredientsTask.Result.Data ?? new List<MealIngredientItemDto>();
        var tips = tipsTask.Result.Data ?? "Nêm nếm vừa miệng, canh độ lửa chuẩn để món ăn giữ trọn vị ngon gia đình.";

        // 2. Tạo phản hồi hướng dẫn quy chuẩn sản phẩm & bảo quản thực phẩm siêu thị
        var sb = new StringBuilder();
        sb.AppendLine($"Thông tin rổ hàng thực phẩm **{dishName}** chuẩn định lượng cho {servings} người ăn (người dùng):");

        sb.AppendLine("\n**1. Danh sách nguyên liệu chuẩn định lượng:**");
        if (ingredients.Count > 0)
        {
            foreach (var ing in ingredients)
            {
                sb.AppendLine($"- {ing.ProductName}: {ing.QuantityToBuy} {ing.Unit}");
            }
        }
        else
        {
            sb.AppendLine("- Nguyên liệu chính theo công thức gia đình tươi ngon có sẵn tại siêu thị.");
        }

        sb.AppendLine("\n**2. Tiêu chuẩn chất lượng & Bảo quản thực phẩm (Siêu thị):**");
        sb.AppendLine($"- {tips}");
        sb.AppendLine("- **Bảo quản lạnh**: Bảo quản ở nhiệt độ 0°C - 4°C đối với thịt cá tươi sống; 4°C - 8°C đối với rau củ quả bọc màng PE thoáng khí.");
        sb.AppendLine("- **Hạn sử dụng**: Ưu tiên sử dụng sản phẩm tươi trong vòng 1-3 ngày hoặc cấp đông -18°C để giữ trọn dưỡng chất.");

        var resultData = new
        {
            DishName = dishName,
            Servings = servings,
            Ingredients = ingredients,
            CookingTips = tips
        };

        SetMemory(context, "LastRecipe", resultData);
        return AgentResultDto.Success(AgentName, sb.ToString(), resultData);
    }

    private static string ExtractDishName(string? prompt)
    {
        if (string.IsNullOrWhiteSpace(prompt))
        {
            return "Rổ hàng thực phẩm tươi sống gia đình";
        }

        var lower = prompt.ToLowerInvariant();
        if (lower.Contains("lẩu bò")) return "Lẩu bò nấm";
        if (lower.Contains("lẩu thái") || lower.Contains("lẩu hải sản")) return "Lẩu hải sản chua cay";
        if (lower.Contains("thịt kho") || lower.Contains("kho tàu")) return "Thịt kho tàu nước dừa";
        if (lower.Contains("canh chua")) return "Canh chua cá bông lau";
        if (lower.Contains("rau muống")) return "Rau muống luộc dầm sấu";
        if (lower.Contains("sườn")) return "Sườn xào chua ngọt";

        return prompt.Length > 30 ? prompt[..30] : prompt;
    }
}
