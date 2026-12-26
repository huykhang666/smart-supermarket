using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Coursework.Data;

public class CatalogCategory
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public ICollection<CatalogProduct> Products { get; set; } = new List<CatalogProduct>();
}

public class CatalogProduct
{
    public int Id { get; set; }
    public string Barcode { get; set; } = "";
    public string Name { get; set; } = "";
    public int CategoryId { get; set; }
    public CatalogCategory Category { get; set; } = null!;
    public decimal Price { get; set; }
    public int Quantity { get; set; }
    public DateTime? ExpiryDate { get; set; }
}

public class CatalogSale
{
    public int Id { get; set; }
    public DateTime SoldAtUtc { get; set; }
    public decimal Total { get; set; }
    public ICollection<CatalogSaleLine> Lines { get; set; } = new List<CatalogSaleLine>();
}

public class CatalogSaleLine
{
    public int Id { get; set; }
    public int SaleId { get; set; }
    public CatalogSale Sale { get; set; } = null!;
    public int ProductId { get; set; }
    public CatalogProduct Product { get; set; } = null!;
    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }
}

public class CatalogDbContext(DbContextOptions<CatalogDbContext> options) : DbContext(options)
{
    public DbSet<CatalogCategory> Categories => Set<CatalogCategory>();
    public DbSet<CatalogProduct> Products => Set<CatalogProduct>();
    public DbSet<CatalogSale> Sales => Set<CatalogSale>();
    public DbSet<CatalogSaleLine> SaleLines => Set<CatalogSaleLine>();

    protected override void OnModelCreating(ModelBuilder model)
    {
        model.Entity<CatalogCategory>().Property(x => x.Name).HasMaxLength(100).IsRequired();
        model.Entity<CatalogCategory>().HasIndex(x => x.Name).IsUnique();
        model.Entity<CatalogProduct>().Property(x => x.Name).HasMaxLength(150).IsRequired();
        model.Entity<CatalogProduct>().Property(x => x.Barcode).HasMaxLength(50).IsRequired();
        model.Entity<CatalogProduct>().HasIndex(x => x.Barcode).IsUnique();
        model.Entity<CatalogProduct>().Property(x => x.Price).HasPrecision(18, 2);
        model.Entity<CatalogProduct>().HasOne(x => x.Category).WithMany(x => x.Products)
            .HasForeignKey(x => x.CategoryId).OnDelete(DeleteBehavior.Restrict);
        model.Entity<CatalogSale>().Property(x => x.Total).HasPrecision(18, 2);
        model.Entity<CatalogSaleLine>().Property(x => x.UnitPrice).HasPrecision(18, 2);
        model.Entity<CatalogSaleLine>().HasOne(x => x.Sale).WithMany(x => x.Lines)
            .HasForeignKey(x => x.SaleId).OnDelete(DeleteBehavior.Cascade);
        model.Entity<CatalogSaleLine>().HasOne(x => x.Product).WithMany()
            .HasForeignKey(x => x.ProductId).OnDelete(DeleteBehavior.Restrict);
    }
}

public static class CatalogDatabase
{
    public static string ConnectionString =>
        Environment.GetEnvironmentVariable("SMART_SUPERMARKET_COURSE_DB")
        ?? @"Server=(localdb)\MSSQLLocalDB;Database=SmartSupermarketCourse;Integrated Security=true";

    public static CatalogDbContext Create() =>
        new(new DbContextOptionsBuilder<CatalogDbContext>().UseSqlServer(ConnectionString).Options);
}

public class CatalogDesignFactory : IDesignTimeDbContextFactory<CatalogDbContext>
{
    public CatalogDbContext CreateDbContext(string[] args) => CatalogDatabase.Create();
}
