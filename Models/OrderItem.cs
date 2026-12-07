
namespace EcommerceApi.Models
{
    public class OrderItem
    {
        public int Id { get; set; }

        // Foreign key
        public int OrderId { get; set; }

        // Foreign key
        public int ProductId { get; set; }

        public int Quantity { get; set; }

        // Price at the time of purchase
        public decimal UnitPrice { get; set; }

        // Navigation properties
        public Order? Order { get; set; }

        public Product? Product { get; set; }
    }
}
