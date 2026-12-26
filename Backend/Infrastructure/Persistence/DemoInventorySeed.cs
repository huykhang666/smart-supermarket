using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using SmartSupermarket.Backend.Domain.Entities;
using SmartSupermarket.Backend.Domain.Enums;

namespace SmartSupermarket.Backend.Infrastructure.Persistence;

internal static class DemoInventorySeed
{
    private sealed record DemoProduct(string Barcode, string SourceBarcode, string Scenario, int MinStock, List<DemoBatch> Batches);
    private sealed record DemoBatch(int Quantity, int ExpiryInDays, string Location);

    public static async Task EnsureAsync(AppDbContext db)
    {
        var path = Path.Combine(AppContext.BaseDirectory, "Data", "demo_inventory.json");
        if (!File.Exists(path))
            path = Path.Combine(Directory.GetCurrentDirectory(), "Backend", "Data", "demo_inventory.json");
        if (!File.Exists(path)) return;

        var examples = JsonSerializer.Deserialize<List<DemoProduct>>(await File.ReadAllTextAsync(path),
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true }) ?? new();
        var localToday = DateTime.UtcNow.AddHours(7).Date;
        await using var transaction = await db.Database.BeginTransactionAsync();
        foreach (var example in examples)
        {
            // Existing demo SKUs are left untouched on subsequent starts.
            if (await db.Products.AnyAsync(p => p.Barcode == example.Barcode)) continue;
            var source = await db.Products.AsNoTracking().FirstOrDefaultAsync(p => p.Barcode == example.SourceBarcode);
            if (source == null) continue;
            var firstExpiry = example.Batches.Count == 0 ? (DateTime?)null :
                DateTime.SpecifyKind(localToday.AddDays(example.Batches.Min(b => b.ExpiryInDays)).AddHours(-7), DateTimeKind.Utc);
            var product = new Product
            {
                Barcode = example.Barcode, ProductName = $"{source.ProductName} (Mẫu kho)",
                CategoryId = source.CategoryId, SupplierId = source.SupplierId, Price = source.Price,
                CostPrice = source.CostPrice, Unit = source.Unit, ImageUrl = source.ImageUrl,
                Status = ProductStatus.Active, ExpiryDate = firstExpiry,
                ManufacturingDate = firstExpiry?.AddDays(-30), CreatedAt = DateTime.UtcNow
            };
            db.Products.Add(product);
            await db.SaveChangesAsync();
            db.Inventories.Add(new Inventory
            {
                ProductId = product.ProductId, BranchId = 1, MinStockLevel = example.MinStock,
                QuantityOnHand = example.Batches.Sum(b => b.Quantity), LastUpdated = DateTime.UtcNow
            });
            for (int i = 0; i < example.Batches.Count; i++)
            {
                var batch = example.Batches[i];
                var expiry = DateTime.SpecifyKind(localToday.AddDays(batch.ExpiryInDays).AddHours(-7), DateTimeKind.Utc);
                db.InventoryBatches.Add(new InventoryBatch
                {
                    ProductId = product.ProductId, BatchCode = $"DEMO-{example.Barcode}-{i + 1}",
                    Quantity = batch.Quantity, ExpiryDate = expiry, ManufacturingDate = expiry.AddDays(-30),
                    StorageLocation = batch.Location, Status = "Good"
                });
            }
            await db.SaveChangesAsync();
        }
        await transaction.CommitAsync();
    }
}
