using Microsoft.EntityFrameworkCore;

namespace Coursework.Data;

public record ProductRow(int Id, string Barcode, string Name, int CategoryId,
    string Category, decimal Price, int Quantity, DateTime? ExpiryDate);
public record CategoryRow(int Id, string Name);
public record ProductInput(string Barcode, string Name, int CategoryId,
    decimal Price, int Quantity, DateTime? ExpiryDate);
public record SaleItem(int ProductId, int Quantity);
public record SaleReportRow(int Id, DateTime SoldAtUtc, int Units, decimal Total);
public record CatalogImportRow(string Barcode, string Name, string Category, decimal Price, int Quantity, DateTime? ExpiryDate);

public sealed class CatalogService
{
    public async Task InitializeAsync()
    {
        await using var db = CatalogDatabase.Create();
        await db.Database.MigrateAsync();
        if (await db.Categories.AnyAsync()) return;
        var categories = new[] {
            new CatalogCategory { Name = "Sữa" }, new CatalogCategory { Name = "Rau củ" },
            new CatalogCategory { Name = "Bánh" }, new CatalogCategory { Name = "Gia vị" }
        };
        db.Categories.AddRange(categories);
        db.Products.AddRange(
            new CatalogProduct { Barcode = "DEMO001", Name = "Sữa chua", Category = categories[0], Price = 7500, Quantity = 40, ExpiryDate = new DateTime(2026, 12, 28) },
            new CatalogProduct { Barcode = "DEMO002", Name = "Rau cải", Category = categories[1], Price = 16000, Quantity = 14, ExpiryDate = new DateTime(2026, 12, 28) },
            new CatalogProduct { Barcode = "DEMO003", Name = "Bánh mì", Category = categories[2], Price = 42000, Quantity = 25, ExpiryDate = new DateTime(2026, 12, 30) },
            new CatalogProduct { Barcode = "DEMO004", Name = "Gia vị", Category = categories[3], Price = 12000, Quantity = 22, ExpiryDate = new DateTime(2027, 1, 10) });
        await db.SaveChangesAsync();
    }

    public async Task<List<CategoryRow>> CategoriesAsync()
    {
        await using var db = CatalogDatabase.Create();
        return await db.Categories.AsNoTracking().OrderBy(x => x.Name)
            .Select(x => new CategoryRow(x.Id, x.Name)).ToListAsync();
    }

    public async Task<List<ProductRow>> ProductsAsync(string? search = null)
    {
        await using var db = CatalogDatabase.Create();
        var query = db.Products.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(x => x.Name.Contains(term) || x.Barcode.Contains(term));
        }
        return await query.OrderBy(x => x.Name)
            .Select(x => new ProductRow(x.Id, x.Barcode, x.Name, x.CategoryId,
                x.Category.Name, x.Price, x.Quantity, x.ExpiryDate)).ToListAsync();
    }

    public async Task SaveCategoryAsync(string name)
    {
        name = name.Trim();
        if (name.Length is 0 or > 100) throw new ArgumentException("Tên danh mục phải từ 1 đến 100 ký tự.");
        await using var db = CatalogDatabase.Create();
        if (await db.Categories.AnyAsync(x => x.Name == name)) throw new ArgumentException("Danh mục đã tồn tại.");
        db.Categories.Add(new CatalogCategory { Name = name });
        await db.SaveChangesAsync();
    }

    public async Task SaveProductAsync(int? id, ProductInput input)
    {
        var name = input.Name.Trim();
        var barcode = input.Barcode.Trim();
        if (name.Length is 0 or > 150 || barcode.Length is 0 or > 50 || input.Price <= 0 || input.Quantity < 0)
            throw new ArgumentException("Kiểm tra tên, mã hàng, giá và số lượng.");
        await using var db = CatalogDatabase.Create();
        if (!await db.Categories.AnyAsync(x => x.Id == input.CategoryId))
            throw new ArgumentException("Danh mục không tồn tại.");
        if (await db.Products.AnyAsync(x => x.Barcode == barcode && (!id.HasValue || x.Id != id.Value)))
            throw new ArgumentException("Mã hàng đã tồn tại.");
        var product = id.HasValue
            ? await db.Products.FindAsync(id.Value) ?? throw new ArgumentException("Không tìm thấy sản phẩm.")
            : new CatalogProduct();
        product.Name = name;
        product.Barcode = barcode;
        product.CategoryId = input.CategoryId;
        product.Price = input.Price;
        product.Quantity = input.Quantity;
        product.ExpiryDate = input.ExpiryDate;
        if (!id.HasValue) db.Products.Add(product);
        await db.SaveChangesAsync();
    }

    public async Task DeleteProductAsync(int id)
    {
        await using var db = CatalogDatabase.Create();
        var product = await db.Products.FindAsync(id) ?? throw new ArgumentException("Không tìm thấy sản phẩm.");
        if (await db.SaleLines.AnyAsync(x => x.ProductId == id))
            throw new ArgumentException("Sản phẩm đã có trong hóa đơn.");
        db.Products.Remove(product);
        await db.SaveChangesAsync();
    }

    public async Task RecordSaleAsync(IReadOnlyList<SaleItem> items)
    {
        if (items.Count == 0 || items.Any(x => x.Quantity <= 0))
            throw new ArgumentException("Số lượng bán phải lớn hơn 0.");
        var lines = items.GroupBy(x => x.ProductId)
            .Select(g => new SaleItem(g.Key, checked(g.Sum(x => x.Quantity)))).OrderBy(x => x.ProductId).ToList();
        await using var db = CatalogDatabase.Create();
        await using var transaction = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
        var sale = new CatalogSale { SoldAtUtc = DateTime.UtcNow };
        foreach (var line in lines)
        {
            var product = await db.Products.AsNoTracking().SingleOrDefaultAsync(x => x.Id == line.ProductId)
                ?? throw new ArgumentException("Không tìm thấy sản phẩm.");
            if (product.ExpiryDate is { } expiry && expiry.Date <= DateTime.UtcNow.Date)
                throw new ArgumentException($"Sản phẩm {product.Name} đã đến hạn sử dụng.");
            int changed = await db.Products.Where(x => x.Id == line.ProductId && x.Quantity >= line.Quantity)
                .ExecuteUpdateAsync(set => set.SetProperty(x => x.Quantity, x => x.Quantity - line.Quantity));
            if (changed != 1) throw new ArgumentException($"Không đủ tồn kho cho {product.Name}.");
            sale.Lines.Add(new CatalogSaleLine { ProductId = product.Id, Quantity = line.Quantity, UnitPrice = product.Price });
            sale.Total += product.Price * line.Quantity;
        }
        db.Sales.Add(sale);
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
    }

    public async Task<List<SaleReportRow>> SalesAsync(DateTime fromUtc, DateTime untilUtc)
    {
        if (untilUtc <= fromUtc) throw new ArgumentException("Khoảng thời gian không hợp lệ.");
        await using var db = CatalogDatabase.Create();
        return await db.Sales.AsNoTracking().Where(x => x.SoldAtUtc >= fromUtc && x.SoldAtUtc < untilUtc)
            .OrderByDescending(x => x.SoldAtUtc)
            .Select(x => new SaleReportRow(x.Id, x.SoldAtUtc, x.Lines.Sum(l => l.Quantity), x.Total))
            .ToListAsync();
    }

    public async Task ImportProductsAsync(IReadOnlyList<CatalogImportRow> rows, IProgress<int>? progress = null)
    {
        if (rows.Count is 0 or > 5000) throw new ArgumentException("Tệp cần từ 1 đến 5.000 dòng.");
        await using var db = CatalogDatabase.Create();
        await using var transaction = await db.Database.BeginTransactionAsync();
        var categories = (await db.Categories.ToListAsync()).ToDictionary(x => x.Name, StringComparer.OrdinalIgnoreCase);
        var codes = (await db.Products.Select(x => x.Barcode).ToListAsync()).ToHashSet(StringComparer.OrdinalIgnoreCase);
        for (int i = 0; i < rows.Count; i++)
        {
            var row = rows[i];
            string barcode = row.Barcode.Trim(), name = row.Name.Trim();
            if (barcode.Length is 0 or > 50 || name.Length is 0 or > 150 || row.Price <= 0 || row.Quantity < 0)
                throw new ArgumentException($"Dòng {i + 2} có dữ liệu không hợp lệ.");
            if (!codes.Add(barcode)) throw new ArgumentException($"Dòng {i + 2} trùng mã hàng.");
            if (!categories.TryGetValue(row.Category.Trim(), out var category))
                throw new ArgumentException($"Dòng {i + 2} có danh mục chưa tồn tại.");
            db.Products.Add(new CatalogProduct { Barcode = barcode, Name = name, CategoryId = category.Id,
                Price = row.Price, Quantity = row.Quantity, ExpiryDate = row.ExpiryDate });
            progress?.Report((i + 1) * 100 / rows.Count);
        }
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
    }
}
