using System.ComponentModel.DataAnnotations;

namespace STMPromoters.Web.Models;

public class PostAdSubmission
{
    [Key]
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid? UserId { get; set; }

    [Required, StringLength(150)]
    public string Name { get; set; } = string.Empty;

    [Required, StringLength(30)]
    [RegularExpression(@"^(\+91[\-\s]?)?[0-9]{10}$", ErrorMessage = "Phone must be a valid 10-digit number or +91 format.")]
    public string Phone { get; set; } = string.Empty;

    [EmailAddress, StringLength(250)]
    public string? Email { get; set; }

    [StringLength(50)]
    public string? OwnerType { get; set; }

    [Required, StringLength(30)]
    public string AdType { get; set; } = string.Empty;

    [Required, StringLength(50)]
    public string PropertyType { get; set; } = string.Empty;

    [Required, StringLength(250)]
    public string Title { get; set; } = string.Empty;

    [Required, StringLength(100)]
    public string Price { get; set; } = string.Empty;

    public decimal? PriceAmount { get; set; }

    public Guid? AssignedAgentId { get; set; }

    public AgentRegistration? AssignedAgent { get; set; }

    public ICollection<PropertyAgentAssignment> AgentAssignments { get; set; } = [];

    [Required, StringLength(250)]
    public string Location { get; set; } = string.Empty;

    [StringLength(250)]
    public string? Address { get; set; }

    [Range(0, 1000000000)]
    public decimal? LandArea { get; set; }

    [StringLength(30)]
    public string? LandAreaUnit { get; set; }

    [Range(0, 1000000000)]
    public decimal? BuiltupArea { get; set; }

    [StringLength(30)]
    public string? BuiltupAreaUnit { get; set; }

    [StringLength(30)]
    public string? Bedrooms { get; set; }

    [StringLength(30)]
    public string? Bathrooms { get; set; }

    [Required, StringLength(50)]
    public string Facing { get; set; } = string.Empty;

    [StringLength(50)]
    public string? PropertyAge { get; set; }

    [StringLength(50)]
    public string? RoadWidth { get; set; }

    [StringLength(50)]
    public string? Availability { get; set; }

    [StringLength(100)]
    public string? Deposit { get; set; }

    [StringLength(50)]
    public string? RentalPreference { get; set; }

    [StringLength(50)]
    public string? WaterSource { get; set; }

    [StringLength(150)]
    public string? CropSoil { get; set; }

    [StringLength(150)]
    public string? SuitableFor { get; set; }

    [StringLength(250)]
    public string? CommercialFacilities { get; set; }

    [StringLength(50)]
    public string? Approval { get; set; }

    [StringLength(50)]
    public string? Utilities { get; set; }

    [StringLength(1000)]
    public string? Amenities { get; set; }

    [StringLength(250)]
    public string? YoutubeUrl { get; set; }

    [StringLength(250)]
    public string? InstagramUrl { get; set; }

    [StringLength(50)]
    public string? HomeTour { get; set; }

    [StringLength(300)]
    public string? HomeTourNotes { get; set; }

    [Required, StringLength(4000)]
    public string Description { get; set; } = string.Empty;

    public bool Consent { get; set; }

    public int ImagesCount { get; set; }

    [Required, StringLength(30)]
    public string Status { get; set; } = "Pending";

    [StringLength(1000)]
    public string? ReviewComment { get; set; }

    public int ViewCount { get; set; }

    public DateTime? ApprovedAt { get; set; }

    public DateTime? SoldAt { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
