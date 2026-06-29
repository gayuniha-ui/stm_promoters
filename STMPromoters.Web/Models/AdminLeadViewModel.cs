namespace STMPromoters.Web.Models;

public class AdminLeadViewModel
{
    public Guid Id { get; set; }
    public string LeadType { get; set; } = string.Empty;
    public Guid UserId { get; set; }
    public Guid PropertyId { get; set; }
    public string PropertyTitle { get; set; } = string.Empty;
    public string PropertyLocation { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public string? Message { get; set; }
    public DateTime? PreferredAt { get; set; }
    public Guid? AssignedAgentId { get; set; }
    public string? AssignedAgentName { get; set; }
    public DateTime CreatedAt { get; set; }
}
