using Coursework.Data;
using Microsoft.EntityFrameworkCore;

var catalog = new CatalogService();
await catalog.InitializeAsync();
var category = (await catalog.CategoriesAsync()).First();
var barcode = $"TEST-{Guid.NewGuid():N}";
var importCode = $"IMPORT-{Guid.NewGuid():N}";
try
{
    await catalog.SaveProductAsync(null, new ProductInput(barcode, "Sản phẩm kiểm thử", category.Id, 10000, 5, null));
    var product = (await catalog.ProductsAsync(barcode)).Single();
    await catalog.SaveProductAsync(product.Id, new ProductInput(barcode, "Sản phẩm kiểm thử sửa", category.Id, 12000, 5, null));
    await catalog.RecordSaleAsync([new SaleItem(product.Id, 2)]);
    var updated = (await catalog.ProductsAsync(barcode)).Single();
    if (updated.Quantity != 3 || updated.Price != 12000) throw new Exception("Stock or update mismatch.");
    try
    {
        await catalog.RecordSaleAsync([new SaleItem(product.Id, 4)]);
        throw new Exception("Overselling was accepted.");
    }
    catch (ArgumentException) { }
    var sales = await catalog.SalesAsync(DateTime.UtcNow.Date.AddDays(-1), DateTime.UtcNow.Date.AddDays(2));
    if (!sales.Any(x => x.Total == 24000 && x.Units == 2)) throw new Exception("Sale report mismatch.");
    await catalog.ImportProductsAsync([new CatalogImportRow(importCode, "Hàng nhập thử", category.Name, 5000, 2, null)]);
    var imported = (await catalog.ProductsAsync(importCode)).Single();
    await catalog.DeleteProductAsync(imported.Id);
    try
    {
        await catalog.ImportProductsAsync([new CatalogImportRow(importCode, "Hàng thử", category.Name, 5000, 2, null),
            new CatalogImportRow(importCode, "Trùng mã", category.Name, 5000, 2, null)]);
        throw new Exception("Duplicate import was accepted.");
    }
    catch (ArgumentException) { }
    if ((await catalog.ProductsAsync(importCode)).Count != 0) throw new Exception("Import was not atomic.");
    Console.WriteLine("PASS: product CRUD, sale, stock validation, revenue report, CSV import transaction.");
}
finally
{
    await using var db = CatalogDatabase.Create();
    var imported = await db.Products.SingleOrDefaultAsync(x => x.Barcode == importCode);
    if (imported is not null) { db.Products.Remove(imported); await db.SaveChangesAsync(); }
    var product = await db.Products.SingleOrDefaultAsync(x => x.Barcode == barcode);
    if (product is not null)
    {
        var sales = await db.Sales.Where(x => x.Lines.Any(l => l.ProductId == product.Id)).ToListAsync();
        db.Sales.RemoveRange(sales);
        await db.SaveChangesAsync();
        db.Products.Remove(product);
        await db.SaveChangesAsync();
    }
}
