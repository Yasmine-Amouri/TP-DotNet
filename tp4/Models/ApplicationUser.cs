using Microsoft.AspNetCore.Identity;

namespace tp4.Models;

public class ApplicationUser : IdentityUser
{
    public string City { get; set; } = string.Empty;

    // Référence logique vers Customer dans RentalDb 
    public int? CustomerId { get; set; }
}
