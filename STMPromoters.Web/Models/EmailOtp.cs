using System.ComponentModel.DataAnnotations;

namespace STMPromoters.Web.Models;

public class EmailOtp
{
    [Key]
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid UserId { get; set; }

    public AppUser? User { get; set; }

    [Required, StringLength(250)]
    public string Email { get; set; } = string.Empty;

    [Required]
    public string OtpHash { get; set; } = string.Empty;

    [Required, StringLength(40)]
    public string Purpose { get; set; } = "signup";

    public DateTime ExpiresAt { get; set; }

    public int Attempts { get; set; }

    public int ResendCount { get; set; }

    public DateTime? LastSentAt { get; set; }

    public DateTime? VerifiedAt { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
