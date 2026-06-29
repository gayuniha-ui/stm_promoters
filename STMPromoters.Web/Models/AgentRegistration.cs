using System.ComponentModel.DataAnnotations;

namespace STMPromoters.Web.Models;

public class AgentRegistration
{
    [Key]
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid? UserId { get; set; }

    [Required, StringLength(150)]
    [Display(Name = "Full name")]
    public string Name { get; set; } = string.Empty;

    [Required, StringLength(30)]
    [RegularExpression(@"^(\+91[\-\s]?)?[0-9]{10}$", ErrorMessage = "Enter a valid 10-digit phone number.")]
    public string Phone { get; set; } = string.Empty;

    [Required, EmailAddress, StringLength(250)]
    public string Email { get; set; } = string.Empty;

    [Required, StringLength(50)]
    [Display(Name = "Agent type")]
    public string AgentType { get; set; } = string.Empty;

    [Required, StringLength(100)]
    [Display(Name = "Property specialization")]
    public string PropertySpecialization { get; set; } = string.Empty;

    [StringLength(150)]
    [Display(Name = "Agency / company")]
    public string? AgencyName { get; set; }

    [Range(0, 60)]
    [Display(Name = "Years of experience")]
    public int? ExperienceYears { get; set; }

    [Required, StringLength(250)]
    [Display(Name = "Area of operation")]
    public string ServiceArea { get; set; } = string.Empty;

    [StringLength(100)]
    [Display(Name = "RERA number")]
    public string? ReraNumber { get; set; }

    [StringLength(1000)]
    public string? Message { get; set; }

    [Range(typeof(bool), "true", "true", ErrorMessage = "You must accept the declaration.")]
    public bool Consent { get; set; }

    [Required, StringLength(30)]
    public string Status { get; set; } = "Pending";

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<PostAdSubmission> AssignedProperties { get; set; } = [];

    public ICollection<PropertyAgentAssignment> PropertyAssignments { get; set; } = [];
}
