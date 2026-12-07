using System.ComponentModel.DataAnnotations;

namespace EcommerceApi.DTOs.Cart;

public sealed class UpdateCartItemRequest
{
    [Range(1, 1000)]
    public int Quantity { get; set; }
}
