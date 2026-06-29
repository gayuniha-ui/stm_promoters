using System.ComponentModel.DataAnnotations;

namespace STMPromoters.Web.Models;

public class PropertyAgentAssignment
{
    [Key]
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid PropertyId { get; set; }

    public PostAdSubmission? Property { get; set; }

    public Guid AgentRegistrationId { get; set; }

    public AgentRegistration? AgentRegistration { get; set; }

    public DateTime AssignedAt { get; set; } = DateTime.UtcNow;
}
