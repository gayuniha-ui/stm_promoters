using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using STMPromoters.Web.Data;
using STMPromoters.Web.Models;
using STMPromoters.Web.Services;

namespace STMPromoters.Web.Controllers;

[ApiController]
public class UserController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly UserAuthService _auth;

    public UserController(AppDbContext db, UserAuthService auth)
    {
        _db = db;
        _auth = auth;
    }

    [HttpGet("/user/profile")]
    public async Task<IActionResult> Profile()
    {
        var user = await RequireUserAsync();
        return user is null ? Unauthorized() : Ok(UserDto.From(user));
    }

    [HttpPut("/user/profile")]
    public async Task<IActionResult> UpdateProfile(UpdateProfileRequest request)
    {
        var user = await RequireUserAsync();
        if (user is null) return Unauthorized();
        user.Name = request.Name?.Trim() ?? user.Name;
        user.Email = request.Email?.Trim() ?? user.Email;
        user.ProfileImage = request.ProfileImage?.Trim() ?? user.ProfileImage;
        user.UserType = NormalizeUserType(request.UserType) ?? user.UserType;
        if (!string.IsNullOrWhiteSpace(request.MobileNumber))
        {
            user.MobileNumber = request.MobileNumber.Trim();
        }

        await _db.SaveChangesAsync();
        return Ok(UserDto.From(user));
    }

    [HttpGet("/user/watchlist")]
    [HttpGet("/users/watchlist")]
    [HttpGet("/users/saved-properties")]
    public async Task<IActionResult> Watchlist()
    {
        var user = await RequireUserAsync();
        if (user is null) return Unauthorized();
        var ids = await _db.UserWatchlist.Where(x => x.UserId == user.Id).OrderByDescending(x => x.CreatedAt).Select(x => x.PropertyId).ToListAsync();
        var properties = await _db.PostAdSubmissions.AsNoTracking().Where(x => ids.Contains(x.Id)).ToListAsync();
        return Ok(properties.Select(ToPropertySummary));
    }

    [HttpGet("/user/recently-viewed")]
    public async Task<IActionResult> RecentlyViewed()
    {
        var user = await RequireUserAsync();
        if (user is null) return Unauthorized();
        var ids = await _db.RecentlyViewedProperties.Where(x => x.UserId == user.Id).OrderByDescending(x => x.ViewedAt).Take(25).Select(x => x.PropertyId).ToListAsync();
        var properties = await _db.PostAdSubmissions.AsNoTracking().Where(x => ids.Contains(x.Id)).ToListAsync();
        return Ok(properties.Select(ToPropertySummary));
    }

    [HttpGet("/user/enquiries")]
    [HttpGet("/users/enquiries")]
    public async Task<IActionResult> Enquiries()
    {
        var user = await RequireUserAsync();
        if (user is null) return Unauthorized();
        var enquiries = await _db.PropertyEnquiries.AsNoTracking()
            .Where(x => x.UserId == user.Id)
            .OrderByDescending(x => x.CreatedAt)
            .ToListAsync();
        var visits = await _db.SiteVisitRequests.AsNoTracking()
            .Where(x => x.UserId == user.Id)
            .OrderByDescending(x => x.CreatedAt)
            .ToListAsync();
        return Ok(new { enquiries, siteVisits = visits });
    }

    [HttpGet("/user/agent-assignments")]
    public async Task<IActionResult> AgentAssignments()
    {
        var user = await RequireUserAsync();
        if (user is null) return Unauthorized();

        var agents = await _db.AgentRegistrations.AsNoTracking()
            .Where(x => x.UserId == user.Id)
            .OrderByDescending(x => x.CreatedAt)
            .ToListAsync();

        if (agents.Count == 0)
        {
            return Ok(new
            {
                agentStatus = "Not registered",
                assignments = Array.Empty<object>()
            });
        }

        var agentIds = agents.Select(x => x.Id).ToArray();
        var properties = await _db.PostAdSubmissions.AsNoTracking()
            .Where(x => (x.AssignedAgentId.HasValue && agentIds.Contains(x.AssignedAgentId.Value)) ||
                        x.AgentAssignments.Any(a => agentIds.Contains(a.AgentRegistrationId)))
            .OrderByDescending(x => x.CreatedAt)
            .ToListAsync();

        var latestAgent = agents[0];
        return Ok(new
        {
            agentStatus = latestAgent.Status,
            agentType = latestAgent.AgentType,
            serviceArea = latestAgent.ServiceArea,
            assignments = properties.Select(ToAgentAssignment)
        });
    }

    [HttpGet("/user/sessions")]
    public async Task<IActionResult> Sessions()
    {
        var user = await RequireUserAsync();
        if (user is null) return Unauthorized();
        var sessions = await _db.UserAuthTokens.AsNoTracking()
            .Where(x => x.UserId == user.Id)
            .OrderByDescending(x => x.CreatedAt)
            .Select(x => new { x.Id, x.CreatedAt, x.LastUsedAt, x.ExpiresAt, active = x.RevokedAt == null && x.ExpiresAt > DateTime.UtcNow, x.DeviceInfo })
            .ToListAsync();
        return Ok(sessions);
    }

    [HttpDelete("/user/sessions/{sessionId:guid}")]
    public async Task<IActionResult> RevokeSession(Guid sessionId)
    {
        var user = await RequireUserAsync();
        if (user is null) return Unauthorized();
        var session = await _db.UserAuthTokens.FirstOrDefaultAsync(x => x.Id == sessionId && x.UserId == user.Id);
        if (session is null) return NotFound();
        session.RevokedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();
        return Ok(new { success = true });
    }

    private async Task<AppUser?> RequireUserAsync() => await _auth.GetCurrentUserAsync(HttpContext);

    private static object ToPropertySummary(PostAdSubmission property) => new
    {
        property.Id,
        property.Title,
        property.Location,
        property.Price,
        property.PropertyType,
        property.Facing,
        property.Approval
    };

    private static object ToAgentAssignment(PostAdSubmission property) => new
    {
        property.Id,
        property.Title,
        property.Location,
        property.Price,
        property.PropertyType,
        property.AdType,
        property.Status,
        property.ViewCount,
        property.CreatedAt,
        property.ApprovedAt,
        property.SoldAt,
        ownerName = property.Name,
        ownerPhone = property.Phone,
        journey = BuildAgentJourney(property)
    };

    private static object[] BuildAgentJourney(PostAdSubmission property)
    {
        var items = new List<object>
        {
            new
            {
                label = "Property submitted",
                status = "Done",
                at = property.CreatedAt,
                note = "Owner/property details were received."
            },
            new
            {
                label = "Assigned by admin",
                status = "Done",
                at = (DateTime?)null,
                note = "This property is assigned to you for follow-up."
            }
        };

        items.Add(new
        {
            label = "Admin review",
            status = property.Status == "Pending" ? "In progress" : "Done",
            at = property.ApprovedAt,
            note = property.Status == "Pending" ? "Waiting for admin approval." : "Property moved past review."
        });

        items.Add(new
        {
            label = "Live listing",
            status = property.Status is "Approved" or "Sold" ? "Done" : "Pending",
            at = property.ApprovedAt,
            note = property.Status is "Approved" or "Sold" ? "Property is visible to buyers." : "Property will go live after approval."
        });

        items.Add(new
        {
            label = "Sold / closed",
            status = property.Status == "Sold" ? "Done" : "Pending",
            at = property.SoldAt,
            note = property.Status == "Sold" ? "Property is marked as sold." : "Sale closure is not marked yet."
        });

        return items.ToArray();
    }

    private static string? NormalizeUserType(string? value) =>
        value?.Trim().ToLowerInvariant() switch
        {
            "buyer" => "Buyer",
            "seller" => "Seller",
            "agent" => "Agent",
            _ => null
        };

    public sealed record UpdateProfileRequest(string? Name, string? Email, string? MobileNumber, string? ProfileImage, string? UserType);
}
