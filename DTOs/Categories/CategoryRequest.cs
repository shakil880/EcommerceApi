using System.ComponentModel.DataAnnotations;

namespace EcommerceApi.DTOs.Categories;

public sealed class CategoryRequest
{
    [Required]
    [StringLength(120, MinimumLength = 2)]
    public string Name { get; set; } = string.Empty;

    [StringLength(1000)]
    public string Description { get; set; } = string.Empty;
}
