namespace STMPromoters.Web.Models;

public class AdminEditPropertyViewModel : PostAdSubmissionViewModel
{
    public Guid Id { get; set; }
    public string AmenitiesText { get; set; } = string.Empty;
    public int ImagesCount { get; set; }
}
