using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using STMPromoters.Web.Data;
using STMPromoters.Web.Models;
using STMPromoters.Web.Services;

namespace STMPromoters.Web.Controllers;

[ApiController]
public class AgentsController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly UserAuthService _auth;

    public AgentsController(AppDbContext db, UserAuthService auth)
    {
        _db = db;
        _auth = auth;
    }

    [HttpPost("/agents/register")]
    public async Task<IActionResult> Register(AgentRegistrationRequest request)
    {
        var user = await RequireUserAsync();
        if (user is null) return Unauthorized(new { error = "Please sign in to register as an agent." });

        var phone = string.IsNullOrWhiteSpace(request.Phone) ? user.MobileNumber : request.Phone.Trim();
        if (string.IsNullOrWhiteSpace(phone) || !UserAuthService.IsValidMobile(phone))
            return BadRequest(new { error = "A valid contact mobile number is required for agent registration." });

        var registration = new AgentRegistration
        {
            UserId = user.Id,
            Name = string.IsNullOrWhiteSpace(request.Name) ? user.Name : request.Name.Trim(),
            Phone = phone,
            Email = string.IsNullOrWhiteSpace(request.Email) ? user.Email : request.Email.Trim(),
            AgentType = request.AgentType.Trim(),
            PropertySpecialization = request.PropertySpecialization.Trim(),
            AgencyName = request.AgencyName?.Trim(),
            ExperienceYears = request.ExperienceYears,
            ServiceArea = request.ServiceArea.Trim(),
            ReraNumber = request.ReraNumber?.Trim(),
            Message = request.Message?.Trim(),
            Consent = true,
            Status = "Pending",
            CreatedAt = DateTime.UtcNow
        };

        _db.AgentRegistrations.Add(registration);
        await EnsureUserRoleAsync(user.Id, "AgentPending");
        await _db.SaveChangesAsync();

        return Ok(new { success = true, id = registration.Id, status = registration.Status });
    }

    [HttpGet("/agents/me")]
    public async Task<IActionResult> Me()
    {
        var user = await RequireUserAsync();
        if (user is null) return Unauthorized();

        var registration = await _db.AgentRegistrations.AsNoTracking()
            .Where(x => x.UserId == user.Id)
            .OrderByDescending(x => x.CreatedAt)
            .FirstOrDefaultAsync();

        return registration is null ? NotFound(new { error = "No agent registration found." }) : Ok(registration);
    }

    [HttpPut("/agents/me")]
    public async Task<IActionResult> UpdateMe(AgentRegistrationRequest request)
    {
        var user = await RequireUserAsync();
        if (user is null) return Unauthorized();

        var registration = await _db.AgentRegistrations
            .Where(x => x.UserId == user.Id)
            .OrderByDescending(x => x.CreatedAt)
            .FirstOrDefaultAsync();
        if (registration is null) return NotFound();

        registration.Name = string.IsNullOrWhiteSpace(request.Name) ? registration.Name : request.Name.Trim();
        registration.Phone = string.IsNullOrWhiteSpace(request.Phone) ? registration.Phone : request.Phone.Trim();
        registration.Email = string.IsNullOrWhiteSpace(request.Email) ? registration.Email : request.Email.Trim();
        registration.AgentType = string.IsNullOrWhiteSpace(request.AgentType) ? registration.AgentType : request.AgentType.Trim();
        registration.PropertySpecialization = string.IsNullOrWhiteSpace(request.PropertySpecialization) ? registration.PropertySpecialization : request.PropertySpecialization.Trim();
        registration.AgencyName = request.AgencyName?.Trim();
        registration.ExperienceYears = request.ExperienceYears;
        registration.ServiceArea = string.IsNullOrWhiteSpace(request.ServiceArea) ? registration.ServiceArea : request.ServiceArea.Trim();
        registration.ReraNumber = request.ReraNumber?.Trim();
        registration.Message = request.Message?.Trim();
        registration.Status = "Pending";

        await EnsureUserRoleAsync(user.Id, "AgentPending");
        await _db.SaveChangesAsync();
        return Ok(new { success = true, id = registration.Id, status = registration.Status });
    }

    [Authorize(Roles = "Admin")]
    [HttpPost("/admin/agents/{id:guid}/approve")]
    public async Task<IActionResult> Approve(Guid id)
    {
        var registration = await _db.AgentRegistrations.FirstOrDefaultAsync(x => x.Id == id);
        if (registration is null) return NotFound();

        registration.Status = "Approved";
        if (registration.UserId is Guid userId)
        {
            var user = await _db.Users.FindAsync(userId);
            if (user is not null) user.UserType = "Agent";
            await EnsureUserRoleAsync(userId, "Agent");
        }

        await _db.SaveChangesAsync();
        return Ok(new { success = true, status = registration.Status });
    }

    [Authorize(Roles = "Admin")]
    [HttpPost("/admin/agents/{id:guid}/reject")]
    public async Task<IActionResult> Reject(Guid id, AgentDecisionRequest request)
    {
        var registration = await _db.AgentRegistrations.FirstOrDefaultAsync(x => x.Id == id);
        if (registration is null) return NotFound();

        registration.Status = "Rejected";
        if (!string.IsNullOrWhiteSpace(request.Reason))
            registration.Message = string.IsNullOrWhiteSpace(registration.Message)
                ? $"Rejected: {request.Reason.Trim()}"
                : $"{registration.Message.Trim()}\nRejected: {request.Reason.Trim()}";

        await _db.SaveChangesAsync();
        return Ok(new { success = true, status = registration.Status });
    }

    private async Task<AppUser?> RequireUserAsync() => await _auth.GetCurrentUserAsync(HttpContext);

    private async Task EnsureUserRoleAsync(Guid userId, string roleName)
    {
        if (!await _db.UserRoles.AnyAsync(x => x.UserId == userId && x.RoleName == roleName))
            _db.UserRoles.Add(new UserRole { UserId = userId, RoleName = roleName });
    }

    public sealed record AgentRegistrationRequest(
        string? Name,
        string? Phone,
        string? Email,
        [Required] string AgentType,
        [Required] string PropertySpecialization,
        string? AgencyName,
        int? ExperienceYears,
        [Required] string ServiceArea,
        string? ReraNumber,
        string? Message);

    public sealed record AgentDecisionRequest(string? Reason);
}
