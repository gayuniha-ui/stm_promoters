using System.ComponentModel.DataAnnotations;

namespace STMPromoters.Web.Models;

public class UserRole
{
    [Key]
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid UserId { get; set; }

    public AppUser? User { get; set; }

    [Required, StringLength(40)]
    public string RoleName { get; set; } = "buyer";

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
