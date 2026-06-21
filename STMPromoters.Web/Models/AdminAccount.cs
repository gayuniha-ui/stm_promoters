using System.ComponentModel.DataAnnotations;

namespace STMPromoters.Web.Models;

public class AdminAccount
{
    [Key, StringLength(100)]
    public string Username { get; set; } = string.Empty;

    [Required]
    public string PasswordHash { get; set; } = string.Empty;

    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}
