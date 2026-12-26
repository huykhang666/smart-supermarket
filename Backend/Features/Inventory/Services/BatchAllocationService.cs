using Microsoft.EntityFrameworkCore;
using SmartSupermarket.Backend.Domain.Entities;
using SmartSupermarket.Backend.Infrastructure.Persistence;

namespace SmartSupermarket.Backend.Features.Inventory.Services;

internal static class BatchAllocationService
{
    // Allocate base units from the earliest valid batches. Legacy products with no
    // batch records continue to use their existing aggregate inventory.
    public static async Task AllocateAsync(AppDbContext db, IReadOnlyList<OrderDetail> details,
        int branchId, CancellationToken cancellationToken, bool recordAllocation = true)
    {
        var productIds = details.Select(d => d.ProductId).Distinct().ToList();
        var batches = await db.InventoryBatches.Where(b => productIds.Contains(b.ProductId))
            .OrderBy(b => b.ExpiryDate).ThenBy(b => b.BatchId).ToListAsync(cancellationToken);
        batches.AddRange(db.InventoryBatches.Local.Where(b => productIds.Contains(b.ProductId) && !batches.Contains(b)));
        batches = batches.OrderBy(b => b.ExpiryDate).ThenBy(b => b.BatchId).ToList();
        var remaining = batches.ToDictionary(b => b.BatchId, b => b.Quantity);
        var plans = new List<(OrderDetail Detail, InventoryBatch Batch, int Quantity)>();
        var firstSellableExpiry = DateTime.UtcNow.AddHours(7).Date.AddDays(1).AddHours(-7);
        foreach (var detail in details)
        {
            var productBatches = batches.Where(b => b.ProductId == detail.ProductId).ToList();
            if (productBatches.Count == 0) continue;
            int needed = checked(detail.Quantity * Math.Max(1, detail.ConversionRate));
            foreach (var batch in productBatches.Where(b => b.BranchId == branchId &&
                         b.ExpiryDate >= firstSellableExpiry && b.Status != "Expired"))
            {
                int take = Math.Min(needed, remaining[batch.BatchId]);
                if (take <= 0) continue;
                plans.Add((detail, batch, take));
                remaining[batch.BatchId] -= take;
                needed -= take;
                if (needed == 0) break;
            }
            if (needed > 0)
                throw new InvalidOperationException($"Lô còn hạn của sản phẩm #{detail.ProductId} không đủ để bán.");
        }
        foreach (var (detail, batch, quantity) in plans)
        {
            batch.Quantity -= quantity;
            if (recordAllocation)
                detail.BatchAllocations.Add(new OrderBatchAllocation { InventoryBatchId = batch.BatchId, Quantity = quantity });
        }
    }

    public static async Task EnsureOpeningBatchAsync(AppDbContext db, int productId, int branchId, int quantity)
    {
        if (quantity <= 0 || await db.InventoryBatches.AnyAsync(b => b.ProductId == productId && b.BranchId == branchId)) return;
        AddBatch(db, productId, branchId, quantity, null, "OPEN");
    }

    public static async Task DeductAsync(AppDbContext db, int productId, int branchId, int quantity)
    {
        var batches = await db.InventoryBatches.Where(b => b.ProductId == productId && b.BranchId == branchId && b.Quantity > 0)
            .OrderBy(b => b.ExpiryDate).ThenBy(b => b.BatchId).ToListAsync();
        // Include an opening batch added to the current context but not saved yet.
        batches.AddRange(db.InventoryBatches.Local.Where(b => b.ProductId == productId && b.BranchId == branchId
            && b.Quantity > 0 && !batches.Contains(b)));
        if (batches.Sum(b => b.Quantity) < quantity)
            throw new InvalidOperationException("Tồn theo lô không đủ để điều chỉnh.");
        foreach (var batch in batches)
        {
            int take = Math.Min(quantity, batch.Quantity);
            batch.Quantity -= take;
            quantity -= take;
            if (quantity == 0) break;
        }
    }

    public static void AddBatch(AppDbContext db, int productId, int branchId, int quantity, DateOnly? expiryDate, string reference)
    {
        db.InventoryBatches.Add(new InventoryBatch
        {
            ProductId = productId, BranchId = branchId, BatchCode = $"{reference}-{Guid.NewGuid():N}",
            Quantity = quantity, ManufacturingDate = DateTime.UtcNow,
            ExpiryDate = expiryDate.HasValue
                ? DateTime.SpecifyKind(expiryDate.Value.ToDateTime(TimeOnly.MinValue).AddHours(-7), DateTimeKind.Utc)
                : DateTime.SpecifyKind(new DateTime(9999, 12, 30), DateTimeKind.Utc),
            StorageLocation = "Kho", Status = "Good"
        });
    }

    public static async Task<int> RestoreAsync(AppDbContext db, OrderDetail detail, int baseUnits,
        CancellationToken cancellationToken)
    {
        var allocations = await db.OrderBatchAllocations.Include(a => a.InventoryBatch)
            .Where(a => a.OrderDetailId == detail.OrderDetailId).OrderBy(a => a.Id)
            .ToListAsync(cancellationToken);
        if (allocations.Count == 0) return baseUnits; // Legacy order without batch allocations.
        int remaining = baseUnits;
        int sellable = 0;
        foreach (var allocation in allocations)
        {
            int restore = Math.Min(remaining, allocation.Quantity - allocation.RestoredQuantity);
            if (restore <= 0) continue;
            if (allocation.InventoryBatch.Status == "Expired" || allocation.InventoryBatch.ExpiryDate < DateTime.UtcNow.AddHours(7).Date.AddDays(1).AddHours(-7))
                allocation.InventoryBatch.DisposedQuantity += restore;
            else
            {
                allocation.InventoryBatch.Quantity += restore;
                sellable += restore;
            }
            allocation.RestoredQuantity += restore;
            remaining -= restore;
            if (remaining == 0) break;
        }
        if (remaining != 0) throw new InvalidOperationException("Số lượng hoàn trả vượt phân bổ theo lô.");
        return sellable;
    }
}
