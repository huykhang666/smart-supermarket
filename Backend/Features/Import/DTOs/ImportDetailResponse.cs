namespace SmartSupermarket.Backend.Features.Import.DTOs;

public sealed record ImportDetailResponse(
    int ImportDetailId, int ImportReceiptId, int ProductId, int Quantity,
    decimal CostPrice, DateOnly? ExpiryDate, decimal SubTotal);
