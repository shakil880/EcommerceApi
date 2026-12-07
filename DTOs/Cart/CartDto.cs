namespace EcommerceApi.DTOs.Cart;

public sealed record CartDto(
    int? Id,
    IReadOnlyList<CartItemDto> Items,
    decimal Total);

public sealed record CartItemDto(
    int Id,
    int ProductId,
    string ProductName,
    string? ImageUrl,
    int Quantity,
    decimal UnitPrice,
    decimal LineTotal);
