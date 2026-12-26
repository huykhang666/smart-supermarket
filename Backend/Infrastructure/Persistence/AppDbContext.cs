using Microsoft.EntityFrameworkCore;
using SmartSupermarket.Backend.Domain.Entities;

namespace SmartSupermarket.Backend.Infrastructure.Persistence;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<User> Users => Set<User>();
    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<PointHistory> PointHistories => Set<PointHistory>();
    public DbSet<Voucher> Vouchers => Set<Voucher>();
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Supplier> Suppliers => Set<Supplier>();
    public DbSet<Product> Products => Set<Product>();
    public DbSet<ProductCategory> ProductCategories => Set<ProductCategory>();
    public DbSet<ProductSupplier> ProductSuppliers => Set<ProductSupplier>();

    // Module 05_Inventory
    public DbSet<Inventory> Inventories => Set<Inventory>();
    public DbSet<StockHistory> StockHistories => Set<StockHistory>();
    public DbSet<DiscountRule> DiscountRules => Set<DiscountRule>();

    // Module 06_Import
    public DbSet<ImportReceipt> ImportReceipts => Set<ImportReceipt>();
    public DbSet<ImportDetail> ImportDetails => Set<ImportDetail>();

    // Module 07_Order & 08_Promotion (Chỉ khai báo 1 lần duy nhất)
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<OrderDetail> OrderDetails => Set<OrderDetail>();
    public DbSet<OrderBatchAllocation> OrderBatchAllocations => Set<OrderBatchAllocation>();
    public DbSet<OrderPromotion> OrderPromotions => Set<OrderPromotion>();
    public DbSet<Payment> Payments => Set<Payment>();
    public DbSet<PaymentTransaction> PaymentTransactions => Set<PaymentTransaction>();
    public DbSet<Promotion> Promotions => Set<Promotion>();

    // Modules 13 & 14 (Employee, ERP Inventory, Import, System)
    public DbSet<Employee> Employees => Set<Employee>();
    public DbSet<Shift> Shifts => Set<Shift>();
    public DbSet<ShiftSession> ShiftSessions => Set<ShiftSession>();
    public DbSet<Attendance> Attendances => Set<Attendance>();
    public DbSet<InventoryBatch> InventoryBatches => Set<InventoryBatch>();
    public DbSet<ImportInvoice> ImportInvoices => Set<ImportInvoice>();
    public DbSet<ImportInvoiceItem> ImportInvoiceItems => Set<ImportInvoiceItem>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
    public DbSet<StockAudit> StockAudits => Set<StockAudit>();
    public DbSet<StockAuditDetail> StockAuditDetails => Set<StockAuditDetail>();
    public DbSet<ProductUnitConversion> ProductUnitConversions => Set<ProductUnitConversion>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<ShiftSession>().HasKey(s => s.SessionId);

        // Apply all IEntityTypeConfiguration classes from this assembly
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
        modelBuilder.Entity<OrderBatchAllocation>(builder =>
        {
            builder.HasKey(x => x.Id);
            builder.HasOne(x => x.OrderDetail).WithMany(x => x.BatchAllocations)
                .HasForeignKey(x => x.OrderDetailId).OnDelete(DeleteBehavior.Cascade);
            builder.HasOne(x => x.InventoryBatch).WithMany()
                .HasForeignKey(x => x.InventoryBatchId).OnDelete(DeleteBehavior.Restrict);
        });
    }
}
