using System.ComponentModel.DataAnnotations;

namespace STMPromoters.Web.Models;

public class AppUser
{
    [Key]
    public Guid Id { get; set; } = Guid.NewGuid();

    [StringLength(150)]
    public string Name { get; set; } = string.Empty;

    [Required, StringLength(30)]
    public string MobileNumber { get; set; } = string.Empty;

    [Required, StringLength(250)]
    public string Email { get; set; } = string.Empty;

    [Required]
    public string PasswordHash { get; set; } = string.Empty;

    [StringLength(500)]
    public string? ProfileImage { get; set; }

    [Required, StringLength(30)]
    public string UserType { get; set; } = "Buyer";

    [Required, StringLength(30)]
    public string AccountStatus { get; set; } = "PendingEmailVerification";

    public bool EmailVerified { get; set; }

    public int FailedLoginAttempts { get; set; }

    public DateTime? LockoutUntil { get; set; }

    public DateTime? LastLoginAt { get; set; }

    public DateTime? DeleteRequestedAt { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}
