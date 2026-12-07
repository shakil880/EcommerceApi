
namespace EcommerceApi.Models
{
    public class Order
    {
        public int Id { get; set; }

        // Foreign key
        public string UserId { get; set; } = string.Empty;

        public decimal TotalAmount { get; set; }

        public string ShippingAddress { get; set; } = string.Empty;

        public string Status { get; set; } = "Pending";

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        // Navigation properties
        public ApplicationUser? User { get; set; }

        public List<OrderItem> Items { get; set; } = new();
    }
}
