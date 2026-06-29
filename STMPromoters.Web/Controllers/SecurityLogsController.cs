using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using STMPromoters.Web.Data;

namespace STMPromoters.Web.Controllers;

[Authorize(Roles = "Admin")]
[ApiController]
public class SecurityLogsController : ControllerBase
{
    private readonly AppDbContext _db;

    public SecurityLogsController(AppDbContext db)
    {
        _db = db;
    }

    [HttpGet("/admin/security-logs")]
    public async Task<IActionResult> SecurityLogs() =>
        Ok(await _db.SecurityAuditLogs.AsNoTracking().OrderByDescending(x => x.CreatedAt).Take(200).ToListAsync());

    [HttpGet("/admin/audit-logs")]
    public async Task<IActionResult> AuditLogs() =>
        Ok(await _db.SecurityAuditLogs.AsNoTracking().OrderByDescending(x => x.CreatedAt).Take(200).ToListAsync());
}
