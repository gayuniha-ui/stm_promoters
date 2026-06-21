namespace STMPromoters.Web.Models;

public class AdminDashboardViewModel
{
    public int Total { get; set; }
    public int Pending { get; set; }
    public int Approved { get; set; }
    public int Sold { get; set; }
    public int TotalViews { get; set; }
    public IReadOnlyList<PostAdSubmission> RecentSubmissions { get; set; } = [];
    public IReadOnlyList<PostAdSubmission> MostViewed { get; set; } = [];
}
