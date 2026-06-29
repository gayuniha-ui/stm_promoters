using System.ComponentModel.DataAnnotations;

namespace STMPromoters.Web.Models;

public class PropertyComparison
{
    [Key]
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid UserId { get; set; }

    [Required, StringLength(1000)]
    public string PropertyIdsCsv { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
