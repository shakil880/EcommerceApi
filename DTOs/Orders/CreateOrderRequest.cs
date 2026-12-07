using System.ComponentModel.DataAnnotations;

namespace EcommerceApi.DTOs.Orders;

public sealed class CreateOrderRequest
{
    [Required]
    [StringLength(1000, MinimumLength = 5)]
    public string ShippingAddress { get; set; } = string.Empty;
}
