using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using STMPromoters.Web.Data;
using STMPromoters.Web.Models;
using STMPromoters.Web.Services;

namespace STMPromoters.Web.Controllers;

[ApiController]
public class PropertyUserActionsController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly UserAuthService _auth;
    private readonly InMemoryRateLimiter _rateLimiter;

    public PropertyUserActionsController(AppDbContext db, UserAuthService auth, InMemoryRateLimiter rateLimiter)
    {
        _db = db;
        _auth = auth;
        _rateLimiter = rateLimiter;
    }

    [HttpPost("/properties/{id:guid}/watchlist")]
    [HttpPost("/properties/{id:guid}/save")]
    public async Task<IActionResult> AddWatchlist(Guid id)
    {
        var user = await RequireUserAsync();
        if (user is null) return Unauthorized(new { error = "Please login or signup to save properties." });
        if (!await PropertyExistsAsync(id)) return NotFound();
        if (!await _db.UserWatchlist.AnyAsync(x => x.UserId == user.Id && x.PropertyId == id))
            _db.UserWatchlist.Add(new UserWatchlistItem { UserId = user.Id, PropertyId = id });
        await _db.SaveChangesAsync();
        return Ok(new { success = true });
    }

    [HttpDelete("/properties/{id:guid}/watchlist")]
    [HttpDelete("/properties/{id:guid}/save")]
    public async Task<IActionResult> RemoveWatchlist(Guid id)
    {
        var user = await RequireUserAsync();
        if (user is null) return Unauthorized();
        await _db.UserWatchlist.Where(x => x.UserId == user.Id && x.PropertyId == id).ExecuteDeleteAsync();
        return Ok(new { success = true });
    }

    [HttpPost("/properties/{id:guid}/view")]
    public async Task<IActionResult> RecordView(Guid id)
    {
        var user = await RequireUserAsync();
        if (user is null) return Unauthorized();
        if (!await PropertyExistsAsync(id)) return NotFound();
        var existing = await _db.RecentlyViewedProperties.FirstOrDefaultAsync(x => x.UserId == user.Id && x.PropertyId == id);
        if (existing is null)
            _db.RecentlyViewedProperties.Add(new RecentlyViewedProperty { UserId = user.Id, PropertyId = id });
        else
            existing.ViewedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();
        return Ok(new { success = true });
    }

    [HttpPost("/properties/compare")]
    public async Task<IActionResult> Compare(CompareRequest request)
    {
        var user = await RequireUserAsync();
        if (user is null) return Unauthorized(new { error = "Please login or signup to compare properties." });
        var ids = request.PropertyIds.Distinct().Take(5).ToArray();
        if (ids.Length < 2) return BadRequest(new { error = "Select at least two properties to compare." });
        _db.PropertyComparisons.Add(new PropertyComparison { UserId = user.Id, PropertyIdsCsv = string.Join(',', ids) });
        await _db.SaveChangesAsync();
        return Ok(new { success = true, propertyIds = ids });
    }

    [HttpPost("/property-enquiry")]
    public async Task<IActionResult> Enquiry(PropertyActionRequest request)
    {
        return await SaveEnquiryAsync(request.PropertyId, request.Message);
    }

    [HttpPost("/properties/{id:guid}/enquiry")]
    public async Task<IActionResult> PropertyEnquiry(Guid id, PropertyMessageRequest request)
    {
        return await SaveEnquiryAsync(id, request.Message);
    }

    private async Task<IActionResult> SaveEnquiryAsync(Guid propertyId, string? message)
    {
        var user = await RequireUserAsync();
        if (user is null) return Unauthorized(new { error = "Please login or signup to contact owner." });
        if (!AllowAction("enquiry", user.Id)) return StatusCode(StatusCodes.Status429TooManyRequests, new { error = "Too many enquiry requests. Please try again later." });
        if (!await PropertyExistsAsync(propertyId)) return NotFound();
        _db.PropertyEnquiries.Add(new PropertyEnquiry { UserId = user.Id, PropertyId = propertyId, Message = message });
        _db.SecurityAuditLogs.Add(new SecurityAuditLog { UserId = user.Id, EventType = "property_enquiry", Details = propertyId.ToString(), IpAddress = HttpContext.Connection.RemoteIpAddress?.ToString() });
        await _db.SaveChangesAsync();
        return Ok(new { success = true, status = "Submitted" });
    }

    [HttpPost("/site-visit")]
    public async Task<IActionResult> SiteVisit(SiteVisitRequestDto request)
    {
        var user = await RequireUserAsync();
        if (user is null) return Unauthorized(new { error = "Please login or signup to schedule site visit." });
        if (!AllowAction("sitevisit", user.Id)) return StatusCode(StatusCodes.Status429TooManyRequests, new { error = "Too many site visit requests. Please try again later." });
        if (!await PropertyExistsAsync(request.PropertyId)) return NotFound();
        _db.SiteVisitRequests.Add(new Models.SiteVisitRequest { UserId = user.Id, PropertyId = request.PropertyId, PreferredAt = request.PreferredAt, Message = request.Message });
        _db.SecurityAuditLogs.Add(new SecurityAuditLog { UserId = user.Id, EventType = "site_visit", Details = request.PropertyId.ToString(), IpAddress = HttpContext.Connection.RemoteIpAddress?.ToString() });
        await _db.SaveChangesAsync();
        return Ok(new { success = true, status = "Requested" });
    }

    private bool AllowAction(string action, Guid userId) => _rateLimiter.Allow($"{action}:{userId}", 10, TimeSpan.FromMinutes(10));

    private async Task<bool> PropertyExistsAsync(Guid id) => await _db.PostAdSubmissions.AnyAsync(x => x.Id == id && x.Status == "Approved");

    private async Task<AppUser?> RequireUserAsync() => await _auth.GetCurrentUserAsync(HttpContext);

    public sealed record CompareRequest([Required] Guid[] PropertyIds);
    public sealed record PropertyActionRequest([Required] Guid PropertyId, string? Message);
    public sealed record PropertyMessageRequest(string? Message);
    public sealed record SiteVisitRequestDto([Required] Guid PropertyId, DateTime? PreferredAt, string? Message);
}
