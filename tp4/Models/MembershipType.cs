using System.ComponentModel.DataAnnotations;

namespace tp4.Models;

public class MembershipType
{
    public int Id { get; set; }

    [Required, StringLength(50)]
    public string Name { get; set; } = string.Empty;

    public int DiscountPercent { get; set; }
}
