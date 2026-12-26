using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using SmartSupermarket.Backend.Domain.Entities;
using SmartSupermarket.Backend.Domain.Enums;
using SmartSupermarket.Backend.Features.Inventory.DTOs.Requests;
using SmartSupermarket.Backend.Features.Inventory.Services;
using SmartSupermarket.Backend.Infrastructure.Persistence;
using Xunit;

namespace SmartSupermarket.Backend.Tests;

public class ShelfLifeProcessorTests
{
    [Fact]
    public async Task Scan_ExpiresOnlyRequestedBranchAndDoesNotDeductTwice()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
        await using var db = new AppDbContext(options);
        db.Categories.Add(new Category { CategoryId = 1, CategoryName = "Sữa", Slug = "sua" });
        db.Products.Add(new Product { ProductId = 1, ProductName = "Sữa", Barcode = "123",
            CategoryId = 1, Status = ProductStatus.Active });
        db.Inventories.AddRange(
            new Inventory { ProductId = 1, BranchId = 1, QuantityOnHand = 15 },
            new Inventory { ProductId = 1, BranchId = 2, QuantityOnHand = 8 });
        db.InventoryBatches.AddRange(
            new InventoryBatch { ProductId = 1, BranchId = 1, BatchCode = "OLD", Quantity = 5, ExpiryDate = DateTime.UtcNow.AddDays(-2) },
            new InventoryBatch { ProductId = 1, BranchId = 1, BatchCode = "NEW", Quantity = 10, ExpiryDate = DateTime.UtcNow.AddDays(20) },
            new InventoryBatch { ProductId = 1, BranchId = 2, BatchCode = "OTHER", Quantity = 8, ExpiryDate = DateTime.UtcNow.AddDays(-2) });
        await db.SaveChangesAsync();
        var processor = new ShelfLifeProcessor(db, NullLogger<ShelfLifeProcessor>.Instance);
        var request = new ShelfLifeScanRequest { BranchId = 1 };
        var result = await processor.ExecuteShelfLifeAndPricingScanAsync(request);
        Assert.Equal(5, result.AffectedItems.Single().AffectedQuantity);
        Assert.Equal(10, (await db.Inventories.SingleAsync(i => i.BranchId == 1)).QuantityOnHand);
        Assert.Equal(8, (await db.Inventories.SingleAsync(i => i.BranchId == 2)).QuantityOnHand);
        await processor.ExecuteShelfLifeAndPricingScanAsync(request);
        Assert.Equal(10, (await db.Inventories.SingleAsync(i => i.BranchId == 1)).QuantityOnHand);
        Assert.Equal(1, await db.StockHistories.CountAsync());
        Assert.Equal(ProductStatus.Active, (await db.Products.SingleAsync()).Status);
    }
}
