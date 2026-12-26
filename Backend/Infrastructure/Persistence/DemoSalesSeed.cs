using Microsoft.EntityFrameworkCore;
using SmartSupermarket.Backend.Domain.Entities;
using SmartSupermarket.Backend.Domain.Enums;

namespace SmartSupermarket.Backend.Infrastructure.Persistence;

internal static class DemoSalesSeed
{
    private const string Marker = "DemoSalesSeedV1";

    // Development-only sample history. The marker makes repeated starts safe.
    public static async Task EnsureAsync(AppDbContext db)
    {
        if (await db.AuditLogs.AnyAsync(x => x.Action == Marker)) return;
        var products = await db.Products.Where(p => p.Status == ProductStatus.Active)
            .OrderBy(p => p.ProductId).Take(100).ToListAsync();
        var cashier = await db.Users.Where(u => u.Username == "staff" || u.Username == "admin")
            .OrderBy(u => u.UserId).FirstOrDefaultAsync();
        if (products.Count < 3 || cashier == null) return;

        var random = new Random(20261226);
        var now = DateTime.UtcNow;
        var localNow = now.AddHours(7);
        var customers = await db.Customers.Select(c => c.CustomerId).Take(12).ToListAsync();
        var orders = new List<Order>();
        for (int day = 6; day >= 0; day--)
        {
            int count = day == 0 ? 6 : 3;
            for (int i = 0; i < count; i++)
            {
                var localDate = localNow.Date.AddDays(-day);
                var localTime = day == 0
                    ? localDate.AddSeconds((localNow - localDate).TotalSeconds * (i + 1) / (count + 1))
                    : localDate.AddHours(8 + i * 5).AddMinutes(random.Next(5, 55));
                var utc = DateTime.SpecifyKind(localTime.AddHours(-7), DateTimeKind.Utc);
                var order = new Order
                {
                    EmployeeId = cashier.UserId, BranchId = 1, OrderDate = utc, CreatedAt = utc,
                    CustomerId = customers.Count > 0 && i % 2 == 0 ? customers[random.Next(customers.Count)] : null,
                    Status = OrderStatus.Completed
                };
                foreach (var product in products.OrderBy(_ => random.Next()).Take(random.Next(2, 5)))
                {
                    int quantity = random.Next(1, 4);
                    decimal subtotal = product.Price * quantity;
                    order.OrderDetails.Add(new OrderDetail
                    {
                        ProductId = product.ProductId, Quantity = quantity, UnitPrice = product.Price,
                        SubTotal = subtotal, UnitName = product.Unit
                    });
                    order.TotalAmount += subtotal;
                }
                order.FinalAmount = order.TotalAmount;
                order.Payments.Add(new Payment
                {
                    PaymentMethod = (PaymentMethod)(1 + i % 3), AmountPaid = order.FinalAmount, PaymentDate = utc
                });
                orders.Add(order);
            }
        }
        db.Orders.AddRange(orders);
        db.AuditLogs.Add(new AuditLog
        {
            Username = "Demo seed", Action = Marker, EntityName = "Orders",
            Details = $"Created {orders.Count} demonstration orders", Timestamp = now
        });
        await db.SaveChangesAsync();
    }
}
