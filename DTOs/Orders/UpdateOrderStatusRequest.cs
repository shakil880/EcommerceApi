using System.ComponentModel.DataAnnotations;

namespace EcommerceApi.DTOs.Orders;

public sealed class UpdateOrderStatusRequest
{
    [Required]
    [RegularExpression("^(Processing|Shipped|Delivered)$")]
    public string Status { get; set; } = string.Empty;
}
