using System.ComponentModel.DataAnnotations;

namespace STMPromoters.Web.Models;

public class UserAuthToken
{
    [Key]
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid UserId { get; set; }

    public AppUser? User { get; set; }

    [Required]
    public string RefreshTokenHash { get; set; } = string.Empty;

    [Required, StringLength(100)]
    public string AccessTokenId { get; set; } = string.Empty;

    public DateTime ExpiresAt { get; set; }

    public DateTime? RevokedAt { get; set; }

    public DateTime? LastUsedAt { get; set; }

    [StringLength(250)]
    public string? DeviceInfo { get; set; }

    [StringLength(64)]
    public string? IpAddress { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
