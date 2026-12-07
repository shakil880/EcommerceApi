
namespace EcommerceApi.Models
{
    public class Cart
    {
        public int Id { get; set; }

        // Foreign key
        public string UserId { get; set; } = string.Empty;

        // Navigation property
        public ApplicationUser? User { get; set; }

        // One cart can contain many cart items
        public List<CartItem> Items { get; set; } = new();
    }
}
