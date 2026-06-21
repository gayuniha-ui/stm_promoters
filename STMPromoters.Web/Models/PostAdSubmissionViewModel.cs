using System.ComponentModel.DataAnnotations;

namespace STMPromoters.Web.Models;

public class PostAdSubmissionViewModel
{
    [Required]
    public string Name { get; set; } = string.Empty;

    [Required]
    public string Phone { get; set; } = string.Empty;

    [EmailAddress]
    public string? Email { get; set; }

    public string? OwnerType { get; set; }

    [Required]
    public string AdType { get; set; } = string.Empty;

    [Required]
    public string PropertyType { get; set; } = string.Empty;

    [Required]
    public string Title { get; set; } = string.Empty;

    [Required]
    public string Price { get; set; } = string.Empty;

    [Required]
    public string Location { get; set; } = string.Empty;

    public string? Address { get; set; }
    public decimal? LandArea { get; set; }
    public string? LandAreaUnit { get; set; }
    public decimal? BuiltupArea { get; set; }
    public string? BuiltupAreaUnit { get; set; }
    public string? Bedrooms { get; set; }
    public string? Bathrooms { get; set; }
    public string? Facing { get; set; }
    public string? PropertyAge { get; set; }
    public string? RoadWidth { get; set; }
    public string? Availability { get; set; }
    public string? Deposit { get; set; }
    public string? RentalPreference { get; set; }
    public string? WaterSource { get; set; }
    public string? CropSoil { get; set; }
    public string? SuitableFor { get; set; }
    public string? CommercialFacilities { get; set; }
    public string? Approval { get; set; }
    public string? Utilities { get; set; }
    public string[]? Amenities { get; set; }
    public string? YoutubeUrl { get; set; }
    public string? InstagramUrl { get; set; }
    public string? HomeTour { get; set; }
    public string? HomeTourNotes { get; set; }

    [Required]
    public string Description { get; set; } = string.Empty;

    public bool Consent { get; set; }
}