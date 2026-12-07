namespace EcommerceApi.DTOs.Categories;

public sealed record CategoryDto(
    int Id,
    string Name,
    string Description,
    int ProductCount);
