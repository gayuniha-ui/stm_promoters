using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using STMPromoters.Web.Data;
using STMPromoters.Web.Models;
using STMPromoters.Web.Services;
using STMPromoters.Web.Utilities;

namespace STMPromoters.Web.Controllers;

[ApiController]
public class PropertyOwnerController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly UserAuthService _auth;

    public PropertyOwnerController(AppDbContext db, UserAuthService auth)
    {
        _db = db;
        _auth = auth;
    }

    [HttpGet("/properties/my")]
    public async Task<IActionResult> MyProperties()
    {
        var user = await RequireUserAsync();
        if (user is null) return Unauthorized(new { error = "Please sign in to view your properties." });

        var properties = await _db.PostAdSubmissions.AsNoTracking()
            .Where(x => x.UserId == user.Id && x.Status != "Deleted")
            .OrderByDescending(x => x.CreatedAt)
            .Select(x => ToSummary(x))
            .ToListAsync();

        return Ok(properties);
    }

    [HttpPost("/properties")]
    public async Task<IActionResult> CreateProperty(CreatePropertyRequest request)
    {
        var user = await RequireUserAsync();
        if (user is null) return Unauthorized(new { error = "Please sign in to post a property." });

        var phone = string.IsNullOrWhiteSpace(request.Phone) ? user.MobileNumber : request.Phone.Trim();
        if (string.IsNullOrWhiteSpace(phone) || !UserAuthService.IsValidMobile(phone))
            return BadRequest(new { error = "A valid contact mobile number is required for property submission." });

        var property = new PostAdSubmission
        {
            UserId = user.Id,
            Name = string.IsNullOrWhiteSpace(request.Name) ? user.Name : request.Name.Trim(),
            Phone = phone,
            Email = string.IsNullOrWhiteSpace(request.Email) ? user.Email : request.Email.Trim(),
            OwnerType = request.OwnerType?.Trim(),
            AdType = request.AdType.Trim(),
            PropertyType = request.PropertyType.Trim(),
            Title = request.Title.Trim(),
            Price = request.Price.Trim(),
            PriceAmount = PriceParser.Parse(request.Price),
            Location = request.Location.Trim(),
            Address = request.Address?.Trim(),
            LandArea = request.LandArea,
            LandAreaUnit = request.LandAreaUnit?.Trim(),
            BuiltupArea = request.BuiltupArea,
            BuiltupAreaUnit = request.BuiltupAreaUnit?.Trim(),
            Bedrooms = request.Bedrooms?.Trim(),
            Bathrooms = request.Bathrooms?.Trim(),
            Facing = string.IsNullOrWhiteSpace(request.Facing) ? "Unknown" : request.Facing.Trim(),
            Approval = request.Approval?.Trim(),
            Amenities = request.Amenities is null ? null : string.Join(",", request.Amenities.Where(x => !string.IsNullOrWhiteSpace(x)).Select(x => x.Trim())),
            Description = request.Description.Trim(),
            Consent = true,
            Status = "Pending",
            CreatedAt = DateTime.UtcNow
        };

        _db.PostAdSubmissions.Add(property);
        await EnsureUserRoleAsync(user.Id, IsOwnerLike(request.OwnerType) ? "Owner" : "Seller");
        await _db.SaveChangesAsync();

        return Ok(new { success = true, id = property.Id, status = property.Status });
    }

    [HttpPut("/properties/{id:guid}")]
    public async Task<IActionResult> UpdateProperty(Guid id, UpdatePropertyRequest request)
    {
        var user = await RequireUserAsync();
        if (user is null) return Unauthorized();

        var property = await _db.PostAdSubmissions.FirstOrDefaultAsync(x => x.Id == id && x.UserId == user.Id && x.Status != "Deleted");
        if (property is null) return NotFound();

        if (!string.IsNullOrWhiteSpace(request.Title)) property.Title = request.Title.Trim();
        if (!string.IsNullOrWhiteSpace(request.Price))
        {
            property.Price = request.Price.Trim();
            property.PriceAmount = PriceParser.Parse(request.Price);
        }
        if (!string.IsNullOrWhiteSpace(request.Location)) property.Location = request.Location.Trim();
        if (request.Address is not null) property.Address = string.IsNullOrWhiteSpace(request.Address) ? null : request.Address.Trim();
        if (request.Description is not null) property.Description = string.IsNullOrWhiteSpace(request.Description) ? property.Description : request.Description.Trim();
        if (request.Amenities is not null) property.Amenities = string.Join(",", request.Amenities.Where(x => !string.IsNullOrWhiteSpace(x)).Select(x => x.Trim()));
        property.Status = "Pending";
        property.ReviewComment = null;

        await _db.SaveChangesAsync();
        return Ok(new { success = true, id = property.Id, status = property.Status });
    }

    [HttpDelete("/properties/{id:guid}")]
    public async Task<IActionResult> DeleteProperty(Guid id)
    {
        var user = await RequireUserAsync();
        if (user is null) return Unauthorized();

        var property = await _db.PostAdSubmissions.FirstOrDefaultAsync(x => x.Id == id && x.UserId == user.Id && x.Status != "Deleted");
        if (property is null) return NotFound();

        property.Status = "Deleted";
        await _db.SaveChangesAsync();
        return Ok(new { success = true });
    }

    private async Task<AppUser?> RequireUserAsync() => await _auth.GetCurrentUserAsync(HttpContext);

    private async Task EnsureUserRoleAsync(Guid userId, string roleName)
    {
        if (!await _db.UserRoles.AnyAsync(x => x.UserId == userId && x.RoleName == roleName))
            _db.UserRoles.Add(new UserRole { UserId = userId, RoleName = roleName });
    }

    private static bool IsOwnerLike(string? ownerType)
    {
        var value = ownerType?.Trim().ToLowerInvariant() ?? string.Empty;
        return value.Contains("owner") || value.Contains("builder") || value.Contains("promoter");
    }

    private static object ToSummary(PostAdSubmission property) => new
    {
        property.Id,
        property.Title,
        property.Location,
        property.Price,
        property.PropertyType,
        property.AdType,
        property.Status,
        property.ReviewComment,
        property.Address,
        property.Description,
        property.CreatedAt,
        property.ApprovedAt,
        property.ViewCount
    };

    public sealed record CreatePropertyRequest(
        string? Name,
        string? Phone,
        string? Email,
        string? OwnerType,
        [Required] string AdType,
        [Required] string PropertyType,
        [Required] string Title,
        [Required] string Price,
        [Required] string Location,
        string? Address,
        decimal? LandArea,
        string? LandAreaUnit,
        decimal? BuiltupArea,
        string? BuiltupAreaUnit,
        string? Bedrooms,
        string? Bathrooms,
        string? Facing,
        string? Approval,
        string[]? Amenities,
        [Required] string Description);

    public sealed record UpdatePropertyRequest(
        string? Title,
        string? Price,
        string? Location,
        string? Address,
        string? Description,
        string[]? Amenities);
}
