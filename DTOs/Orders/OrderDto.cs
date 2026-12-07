namespace EcommerceApi.DTOs.Orders;

public sealed record OrderDto(
    int Id,
    string UserId,
    decimal TotalAmount,
    string ShippingAddress,
    string Status,
    DateTime CreatedAt,
    IReadOnlyList<OrderItemDto> Items);

public sealed record OrderItemDto(
    int ProductId,
    string ProductName,
    int Quantity,
    decimal UnitPrice,
    decimal LineTotal);
