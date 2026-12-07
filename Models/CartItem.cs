
namespace EcommerceApi.Models
{
    public class CartItem
    {
        public int Id { get; set; }

        // Foreign key
        public int CartId { get; set; }

        // Foreign key
        public int ProductId { get; set; }

        public int Quantity { get; set; }

        // Navigation properties
        public Cart? Cart { get; set; }

        public Product? Product { get; set; }
    }
}
