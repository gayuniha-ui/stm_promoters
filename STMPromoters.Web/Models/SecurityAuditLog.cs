using System.ComponentModel.DataAnnotations;

namespace STMPromoters.Web.Models;

public class SecurityAuditLog
{
    [Key]
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid? UserId { get; set; }

    [Required, StringLength(80)]
    public string EventType { get; set; } = string.Empty;

    [StringLength(500)]
    public string? Details { get; set; }

    [StringLength(64)]
    public string? IpAddress { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
