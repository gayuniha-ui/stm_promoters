using System.ComponentModel.DataAnnotations;

namespace STMPromoters.Web.Models;

public class PropertyEnquiry
{
    [Key]
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid UserId { get; set; }

    public Guid PropertyId { get; set; }

    public Guid? AssignedAgentId { get; set; }

    public AgentRegistration? AssignedAgent { get; set; }

    [StringLength(1000)]
    public string? Message { get; set; }

    [Required, StringLength(30)]
    public string Status { get; set; } = "Submitted";

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
