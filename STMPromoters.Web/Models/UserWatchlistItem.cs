using System.ComponentModel.DataAnnotations;

namespace STMPromoters.Web.Models;

public class UserWatchlistItem
{
    [Key]
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid UserId { get; set; }

    public Guid PropertyId { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
