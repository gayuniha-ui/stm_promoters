namespace STMPromoters.Web.Models;

public class AdminEditPropertyViewModel : PostAdSubmissionViewModel
{
    public Guid Id { get; set; }
    public string? AmenitiesText { get; set; }
    public int ImagesCount { get; set; }
    public Guid? AssignedAgentId { get; set; }
    public List<Guid> AssignedAgentIds { get; set; } = [];
}
