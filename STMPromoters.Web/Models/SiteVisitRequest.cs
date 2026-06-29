using System.ComponentModel.DataAnnotations;

namespace STMPromoters.Web.Models;

public class SiteVisitRequest
{
    [Key]
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid UserId { get; set; }

    public Guid PropertyId { get; set; }

    public Guid? AssignedAgentId { get; set; }

    public AgentRegistration? AssignedAgent { get; set; }

    public DateTime? PreferredAt { get; set; }

    [StringLength(1000)]
    public string? Message { get; set; }

    [Required, StringLength(30)]
    public string Status { get; set; } = "Requested";

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
