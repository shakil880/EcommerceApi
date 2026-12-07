
using Microsoft.AspNetCore.Identity;

namespace EcommerceApi.Models
{
    public class ApplicationUser : IdentityUser
    {
        public string FullName { get; set; } = string.Empty;

        // Navigation properties
        public Cart? Cart { get; set; }

        public List<Order> Orders { get; set; } = new();
    }
}
