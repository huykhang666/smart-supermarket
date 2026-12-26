namespace SmartSupermarket.Backend.Domain.Entities;

public class OrderBatchAllocation
{
    public int Id { get; set; }
    public int OrderDetailId { get; set; }
    public int InventoryBatchId { get; set; }
    public int Quantity { get; set; }
    public int RestoredQuantity { get; set; }
    public OrderDetail OrderDetail { get; set; } = null!;
    public InventoryBatch InventoryBatch { get; set; } = null!;
}
