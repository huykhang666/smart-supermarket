using Microsoft.EntityFrameworkCore;
using SmartSupermarket.Backend.Domain.Entities;

namespace SmartSupermarket.Backend.Infrastructure.Persistence;

internal static class DemoStockAuditSeed
{
    private const string Marker = "Phiếu mẫu trình diễn kiểm kê";

    public static async Task EnsureAsync(AppDbContext db)
    {
        if (await db.StockAudits.AnyAsync(a => a.Notes == Marker)) return;
        var stock = await db.Inventories.Where(i => i.BranchId == 1)
            .Include(i => i.Product).OrderBy(i => i.ProductId).ToListAsync();
        var groups = stock.GroupBy(i => i.Product.CategoryId).OrderBy(g => g.Key)
            .Select(g => g.ToList()).ToList();
        var selected = new List<Inventory>();
        for (int index = 0; selected.Count < 12 && groups.Any(g => g.Count > index); index++)
            foreach (var group in groups.Where(g => g.Count > index))
            {
                if (selected.Count == 12) break;
                selected.Add(group[index]);
            }
        if (selected.Count == 0) return;

        var cases = new (int Delta, string Reason, string Note)[]
        {
            (0, "Khớp", "Đếm đủ tại kệ"),
            (0, "Khớp", "Đã đối chiếu mã vạch"),
            (-2, "Hàng dập nát", "Hai đơn vị hỏng bao bì"),
            (3, "Thừa hàng", "Tìm thấy hàng xếp nhầm kệ"),
            (0, "Khớp", "Số thực tế đúng sổ"),
            (-1, "Hết hạn sử dụng", "Một đơn vị quá hạn"),
            (-4, "Thất thoát chưa rõ nguyên nhân", "Cần kiểm tra lại khu vực"),
            (2, "Thừa hàng", "Hàng chuyển kệ chưa ghi nhận"),
            (0, "Khớp", "Đã đếm tại quầy"),
            (-3, "Hàng dập nát", "Ba đơn vị hỏng khi vận chuyển"),
            (0, "Khớp", "Đã đối chiếu tồn"),
            (1, "Thừa hàng", "Phát hiện thêm một đơn vị")
        };
        var audit = new StockAudit
        {
            Id = Guid.NewGuid(), AuditDate = DateTime.UtcNow, CreatedBy = "Demo kiểm kê",
            Zone = "Tất cả kệ hàng", Status = "Draft", Notes = Marker
        };
        for (int i = 0; i < selected.Count; i++)
        {
            var inv = selected[i];
            var sample = cases[i];
            audit.Details.Add(new StockAuditDetail
            {
                Id = Guid.NewGuid(), StockAuditId = audit.Id, Barcode = inv.Product.Barcode,
                SystemQty = inv.QuantityOnHand, ActualQty = Math.Max(0, inv.QuantityOnHand + sample.Delta),
                UnitPrice = inv.Product.CostPrice ?? inv.Product.Price,
                LossReason = sample.Reason, Notes = sample.Note
            });
        }
        db.StockAudits.Add(audit);
        await db.SaveChangesAsync();
    }
}
