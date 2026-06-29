using System.ComponentModel.DataAnnotations;

namespace STMPromoters.Web.Models;

public class RecentlyViewedProperty
{
    [Key]
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid UserId { get; set; }

    public Guid PropertyId { get; set; }

    public DateTime ViewedAt { get; set; } = DateTime.UtcNow;
}
