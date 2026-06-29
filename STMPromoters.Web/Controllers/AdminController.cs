using System.Globalization;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using STMPromoters.Web.Data;
using STMPromoters.Web.Models;
using STMPromoters.Web.Utilities;

namespace STMPromoters.Web.Controllers;

[Authorize]
public class AdminController : Controller
{
    private static readonly string[] ValidStatuses = ["Pending", "Approved", "Rejected", "Sold"];
    private static readonly string[] ValidAgentStatuses = ["Pending", "Approved", "Rejected"];
    private readonly AppDbContext _db;
    private readonly IPasswordHasher<AdminAccount> _passwordHasher;
    private readonly IConfiguration _configuration;

    public AdminController(AppDbContext db, IPasswordHasher<AdminAccount> passwordHasher, IConfiguration configuration)
    {
        _db = db;
        _passwordHasher = passwordHasher;
        _configuration = configuration;
    }

    [AllowAnonymous]
    [HttpGet]
    public IActionResult Login(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true)
            return RedirectToAction(nameof(Index));

        return View(new AdminLoginViewModel { ReturnUrl = returnUrl });
    }

    [AllowAnonymous]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(AdminLoginViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        var account = await _db.AdminAccounts.SingleOrDefaultAsync(x => x.Username == model.Username);
        var verification = account is null
            ? PasswordVerificationResult.Failed
            : _passwordHasher.VerifyHashedPassword(account, account.PasswordHash, model.Password);
        if (account is null || verification == PasswordVerificationResult.Failed)
        {
            ModelState.AddModelError(string.Empty, "Invalid username or password.");
            return View(model);
        }

        var identity = new ClaimsIdentity(
            [new Claim(ClaimTypes.Name, account.Username), new Claim(ClaimTypes.Role, "Admin")],
            CookieAuthenticationDefaults.AuthenticationScheme);

        await HttpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            new ClaimsPrincipal(identity),
            new AuthenticationProperties { IsPersistent = false });

        if (!string.IsNullOrWhiteSpace(model.ReturnUrl) && Url.IsLocalUrl(model.ReturnUrl))
            return LocalRedirect(model.ReturnUrl);

        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public IActionResult ChangePassword() => View(new AdminChangePasswordViewModel());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangePassword(AdminChangePasswordViewModel model)
    {
        if (!ModelState.IsValid) return View(model);

        var username = User.Identity?.Name;
        var account = await _db.AdminAccounts.SingleOrDefaultAsync(x => x.Username == username);
        if (account is null || _passwordHasher.VerifyHashedPassword(account, account.PasswordHash, model.CurrentPassword) == PasswordVerificationResult.Failed)
        {
            ModelState.AddModelError(nameof(model.CurrentPassword), "Current password is incorrect.");
            return View(model);
        }

        account.PasswordHash = _passwordHasher.HashPassword(account, model.NewPassword);
        account.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        TempData["Message"] = "Password changed. Please sign in with your new password.";
        return RedirectToAction(nameof(Login));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToAction(nameof(Login));
    }

    public async Task<IActionResult> Index()
    {
        var submissions = _db.PostAdSubmissions.AsNoTracking();
        var model = new AdminDashboardViewModel
        {
            Total = await submissions.CountAsync(),
            Pending = await submissions.CountAsync(x => x.Status == "Pending"),
            Approved = await submissions.CountAsync(x => x.Status == "Approved"),
            Sold = await submissions.CountAsync(x => x.Status == "Sold"),
            TotalViews = await submissions.SumAsync(x => (int?)x.ViewCount) ?? 0,
            RecentSubmissions = await submissions.OrderByDescending(x => x.CreatedAt).Take(8).ToListAsync(),
            MostViewed = await submissions.Where(x => x.Status == "Approved" || x.Status == "Sold")
                .OrderByDescending(x => x.ViewCount).Take(5).ToListAsync()
        };
        return View(model);
    }

    public async Task<IActionResult> Submissions(string? status = null, string? search = null, int page = 1)
    {
        var query = _db.PostAdSubmissions.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(status) && ValidStatuses.Contains(status, StringComparer.OrdinalIgnoreCase))
            query = query.Where(x => x.Status == status);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLower();
            query = query.Where(x => x.Title.ToLower().Contains(term) ||
                                     x.Location.ToLower().Contains(term) ||
                                     x.Name.ToLower().Contains(term) ||
                                     x.Phone.Contains(term));
        }

        ViewBag.Status = status;
        ViewBag.Search = search;
        page = Math.Max(page, 1);
        var pageSize = Math.Clamp(_configuration.GetValue<int>("Database:AdminPageSize"), 1, 100);
        var total = await query.CountAsync();
        var totalPages = Math.Max(1, (int)Math.Ceiling(total / (double)pageSize));
        page = Math.Min(page, totalPages);
        ViewBag.TotalSubmissions = total;
        ViewBag.CurrentPage = page;
        ViewBag.TotalPages = totalPages;
        return View(await query.OrderByDescending(x => x.CreatedAt)
            .Skip((page - 1) * pageSize).Take(pageSize).ToListAsync());
    }

    public async Task<IActionResult> Agents(string? status = null, string? search = null, int page = 1)
    {
        var query = _db.AgentRegistrations.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(status) && ValidAgentStatuses.Contains(status, StringComparer.OrdinalIgnoreCase))
            query = query.Where(x => x.Status == status);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLower();
            query = query.Where(x => x.Name.ToLower().Contains(term) ||
                                     x.Phone.Contains(term) ||
                                     x.Email.ToLower().Contains(term) ||
                                     x.ServiceArea.ToLower().Contains(term) ||
                                     x.PropertySpecialization.ToLower().Contains(term));
        }

        ViewBag.Status = status;
        ViewBag.Search = search;
        page = Math.Max(page, 1);
        var pageSize = Math.Clamp(_configuration.GetValue<int>("Database:AdminPageSize"), 1, 100);
        var total = await query.CountAsync();
        var totalPages = Math.Max(1, (int)Math.Ceiling(total / (double)pageSize));
        page = Math.Min(page, totalPages);
        ViewBag.TotalAgents = total;
        ViewBag.CurrentPage = page;
        ViewBag.TotalPages = totalPages;

        return View(await query.OrderByDescending(x => x.CreatedAt)
            .Skip((page - 1) * pageSize).Take(pageSize).ToListAsync());
    }

    public async Task<IActionResult> Leads()
    {
        await EnsureLeadAssignmentSchemaAsync();
        await LoadAgentOptionsAsync();

        var enquiries = await (
            from lead in _db.PropertyEnquiries.AsNoTracking()
            join property in _db.PostAdSubmissions.AsNoTracking() on lead.PropertyId equals property.Id
            join agent in _db.AgentRegistrations.AsNoTracking() on lead.AssignedAgentId equals agent.Id into assigned
            from agent in assigned.DefaultIfEmpty()
            orderby lead.CreatedAt descending
            select new AdminLeadViewModel
            {
                Id = lead.Id,
                LeadType = "Enquiry",
                UserId = lead.UserId,
                PropertyId = lead.PropertyId,
                PropertyTitle = property.Title,
                PropertyLocation = property.Location,
                Status = lead.Status,
                Message = lead.Message,
                AssignedAgentId = lead.AssignedAgentId,
                AssignedAgentName = agent == null ? null : agent.Name,
                CreatedAt = lead.CreatedAt
            }).Take(100).ToListAsync();

        var visits = await (
            from lead in _db.SiteVisitRequests.AsNoTracking()
            join property in _db.PostAdSubmissions.AsNoTracking() on lead.PropertyId equals property.Id
            join agent in _db.AgentRegistrations.AsNoTracking() on lead.AssignedAgentId equals agent.Id into assigned
            from agent in assigned.DefaultIfEmpty()
            orderby lead.CreatedAt descending
            select new AdminLeadViewModel
            {
                Id = lead.Id,
                LeadType = "Site visit",
                UserId = lead.UserId,
                PropertyId = lead.PropertyId,
                PropertyTitle = property.Title,
                PropertyLocation = property.Location,
                Status = lead.Status,
                Message = lead.Message,
                PreferredAt = lead.PreferredAt,
                AssignedAgentId = lead.AssignedAgentId,
                AssignedAgentName = agent == null ? null : agent.Name,
                CreatedAt = lead.CreatedAt
            }).Take(100).ToListAsync();

        return View(enquiries.Concat(visits).OrderByDescending(x => x.CreatedAt).ToList());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AssignLeadAgent(Guid id, string leadType, Guid? assignedAgentId)
    {
        await EnsureLeadAssignmentSchemaAsync();

        if (assignedAgentId.HasValue &&
            !await _db.AgentRegistrations.AnyAsync(x => x.Id == assignedAgentId.Value && x.Status == "Approved"))
        {
            TempData["Message"] = "Select only an approved agent for lead assignment.";
            return RedirectToAction(nameof(Leads));
        }

        if (leadType.Equals("Enquiry", StringComparison.OrdinalIgnoreCase))
        {
            var lead = await _db.PropertyEnquiries.FirstOrDefaultAsync(x => x.Id == id);
            if (lead is null) return NotFound();
            lead.AssignedAgentId = assignedAgentId;
        }
        else if (leadType.Equals("Site visit", StringComparison.OrdinalIgnoreCase))
        {
            var lead = await _db.SiteVisitRequests.FirstOrDefaultAsync(x => x.Id == id);
            if (lead is null) return NotFound();
            lead.AssignedAgentId = assignedAgentId;
        }
        else
        {
            return BadRequest();
        }

        await _db.SaveChangesAsync();
        TempData["Message"] = "Lead assignment updated.";
        return RedirectToAction(nameof(Leads));
    }

    public async Task<IActionResult> AgentReview(Guid id)
    {
        await EnsurePropertyAgentAssignmentSchemaAsync();
        var agent = await _db.AgentRegistrations.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id);
        if (agent is null) return NotFound();

        ViewBag.AssignedProperties = await _db.PostAdSubmissions.AsNoTracking()
            .Where(x => x.AssignedAgentId == id || x.AgentAssignments.Any(a => a.AgentRegistrationId == id))
            .OrderByDescending(x => x.CreatedAt)
            .ToListAsync();

        return View(agent);
    }

    [HttpGet]
    public async Task<IActionResult> EditAgent(Guid id)
    {
        var agent = await _db.AgentRegistrations.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id);
        return agent is null ? NotFound() : View(ToEditAgentModel(agent));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EditAgent(Guid id, AdminEditAgentViewModel model)
    {
        if (id != model.Id) return BadRequest();

        if (!ValidAgentStatuses.Contains(model.Status, StringComparer.OrdinalIgnoreCase))
            ModelState.AddModelError(nameof(model.Status), "Select a valid agent status.");

        if (!ModelState.IsValid) return View(model);

        var agent = await _db.AgentRegistrations.FirstOrDefaultAsync(x => x.Id == id);
        if (agent is null) return NotFound();

        agent.Name = model.Name.Trim();
        agent.Phone = model.Phone.Trim();
        agent.Email = CleanRequired(model.Email);
        agent.AgentType = CleanRequired(model.AgentType);
        agent.PropertySpecialization = CleanRequired(model.PropertySpecialization);
        agent.AgencyName = CleanOptional(model.AgencyName);
        agent.ExperienceYears = model.ExperienceYears;
        agent.ServiceArea = CleanRequired(model.ServiceArea);
        agent.ReraNumber = CleanOptional(model.ReraNumber);
        agent.Message = CleanOptional(model.Message);
        agent.Status = ValidAgentStatuses.First(x => x.Equals(model.Status, StringComparison.OrdinalIgnoreCase));

        if (agent.Status == "Approved") await PromoteAgentUserAsync(agent);

        await _db.SaveChangesAsync();
        TempData["Message"] = $"{agent.Name} details were updated.";
        return RedirectToAction(nameof(AgentReview), new { id = agent.Id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> ApproveAgent(Guid id, string? returnUrl = null) => ChangeAgentStatus(id, "Approved", returnUrl);

    [HttpPost]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> MarkAgentPending(Guid id, string? returnUrl = null) => ChangeAgentStatus(id, "Pending", returnUrl);

    [HttpPost]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> RejectAgent(Guid id, string? returnUrl = null) => ChangeAgentStatus(id, "Rejected", returnUrl);

    public async Task<IActionResult> Review(Guid id)
    {
        await EnsurePropertyAgentAssignmentSchemaAsync();
        var submission = await _db.PostAdSubmissions.AsNoTracking()
            .Include(x => x.AssignedAgent)
            .Include(x => x.AgentAssignments)
                .ThenInclude(x => x.AgentRegistration)
            .FirstOrDefaultAsync(x => x.Id == id);
        return submission is null ? NotFound() : View(submission);
    }

    [HttpGet]
    public async Task<IActionResult> Edit(Guid id)
    {
        await EnsurePropertyAgentAssignmentSchemaAsync();
        var x = await _db.PostAdSubmissions.AsNoTracking()
            .Include(p => p.AgentAssignments)
            .FirstOrDefaultAsync(p => p.Id == id);
        if (x is null) return NotFound();

        await LoadAgentOptionsAsync(x.Location);
        return View(ToEditModel(x));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(Guid id, AdminEditPropertyViewModel model)
    {
        await EnsurePropertyAgentAssignmentSchemaAsync();
        if (id != model.Id) return BadRequest();
        ClearAdminOnlyIgnoredModelState();
        if (!ModelState.IsValid)
        {
            ModelState.AddModelError(string.Empty, "The record was not saved because some fields need attention. Please review the messages below.");
            return await EditViewWithCurrentImagesAsync(id, model);
        }

        var assignedAgentIds = model.AssignedAgentIds.Distinct().ToList();

        if (assignedAgentIds.Count > 0)
        {
            var approvedCount = await _db.AgentRegistrations
                .CountAsync(x => assignedAgentIds.Contains(x.Id) && x.Status == "Approved");
            if (approvedCount != assignedAgentIds.Count)
            {
                ModelState.AddModelError(nameof(model.AssignedAgentIds), "Select only approved agents.");
                return await EditViewWithCurrentImagesAsync(id, model);
            }
        }

        var x = await _db.PostAdSubmissions.FirstOrDefaultAsync(p => p.Id == id);
        if (x is null) return NotFound();

        x.Name = model.Name.Trim();
        x.Phone = model.Phone.Trim();
        x.Email = Clean(model.Email);
        x.OwnerType = Clean(model.OwnerType);
        x.AdType = model.AdType.Trim();
        x.PropertyType = model.PropertyType.Trim();
        x.Title = model.Title.Trim();
        x.Price = model.Price.Trim();
        x.PriceAmount = PriceParser.Parse(model.Price);
        x.AssignedAgentId = assignedAgentIds.FirstOrDefault();
        if (x.AssignedAgentId == Guid.Empty) x.AssignedAgentId = null;
        x.Location = model.Location.Trim();
        x.Address = Clean(model.Address);
        x.LandArea = model.LandArea;
        x.LandAreaUnit = Clean(model.LandAreaUnit);
        x.BuiltupArea = model.BuiltupArea;
        x.BuiltupAreaUnit = Clean(model.BuiltupAreaUnit);
        x.Bedrooms = Clean(model.Bedrooms);
        x.Bathrooms = Clean(model.Bathrooms);
        x.Facing = Clean(model.Facing) ?? "Unknown";
        x.PropertyAge = Clean(model.PropertyAge);
        x.RoadWidth = Clean(model.RoadWidth);
        x.Availability = Clean(model.Availability);
        x.Deposit = Clean(model.Deposit);
        x.RentalPreference = Clean(model.RentalPreference);
        x.WaterSource = Clean(model.WaterSource);
        x.CropSoil = Clean(model.CropSoil);
        x.SuitableFor = Clean(model.SuitableFor);
        x.CommercialFacilities = Clean(model.CommercialFacilities);
        x.Approval = Clean(model.Approval);
        x.Utilities = Clean(model.Utilities);
        x.Amenities = Clean(model.AmenitiesText);
        x.YoutubeUrl = Clean(model.YoutubeUrl);
        x.InstagramUrl = Clean(model.InstagramUrl);
        x.HomeTour = Clean(model.HomeTour);
        x.HomeTourNotes = Clean(model.HomeTourNotes);
        x.Description = model.Description.Trim();

        try
        {
            await _db.SaveChangesAsync();
            await SyncPropertyAgentAssignmentsAsync(x.Id, assignedAgentIds);
        }
        catch (DbUpdateConcurrencyException ex)
        {
            ModelState.AddModelError(string.Empty, $"The property record could not be saved because it changed while editing: {GetRootMessage(ex)}");
            return await EditViewWithCurrentImagesAsync(id, model);
        }
        catch (DbUpdateException ex)
        {
            ModelState.AddModelError(string.Empty, $"The property record could not be saved: {GetRootMessage(ex)}");
            return await EditViewWithCurrentImagesAsync(id, model);
        }

        try
        {
            await AddUploadedImagesAsync(x);
            await _db.SaveChangesAsync();
            TempData["Message"] = "Property record updated successfully.";
        }
        catch (InvalidDataException ex)
        {
            TempData["Message"] = $"Property record updated, but images were not uploaded: {ex.Message}";
        }
        catch (DbUpdateException ex)
        {
            TempData["Message"] = $"Property record updated, but images could not be saved: {GetRootMessage(ex)}";
        }

        return RedirectToAction(nameof(Review), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteImage(Guid propertyId, short index)
    {
        var submission = await _db.PostAdSubmissions.FindAsync(propertyId);
        if (submission is null) return NotFound();

        var image = await _db.PostAdImages
            .FirstOrDefaultAsync(x => x.PostAdSubmissionId == propertyId && x.ImageIndex == index);
        if (image is null) return NotFound();

        _db.PostAdImages.Remove(image);
        await _db.SaveChangesAsync();
        await ReindexImagesAsync(submission);

        TempData["Message"] = "Property image deleted.";
        return RedirectToAction(nameof(Edit), new { id = propertyId });
    }

    [HttpGet]
    public async Task<IActionResult> PropertyImage(Guid propertyId, short index)
    {
        var image = await _db.PostAdImages.AsNoTracking()
            .Where(x => x.PostAdSubmissionId == propertyId && x.ImageIndex == index)
            .Select(x => new { x.Data, x.ContentType })
            .FirstOrDefaultAsync();
        return image is null ? NotFound() : File(image.Data, image.ContentType ?? "application/octet-stream");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> Approve(Guid id) => ChangeStatus(id, "Approved");

    [HttpPost]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> MarkPending(Guid id) => ChangeStatus(id, "Pending");

    [HttpPost]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> MarkSold(Guid id) => ChangeStatus(id, "Sold");

    [HttpPost]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> Reject(Guid id, string? reviewComment) => ChangeStatus(id, "Rejected", reviewComment);

    private async Task<IActionResult> ChangeStatus(Guid id, string status, string? reviewComment = null)
    {
        var submission = await _db.PostAdSubmissions.FindAsync(id);
        if (submission is null) return NotFound();

        submission.Status = status;
        if (status == "Approved")
        {
            submission.ApprovedAt ??= DateTime.UtcNow;
            submission.SoldAt = null;
            submission.ReviewComment = null;
        }
        else if (status == "Sold")
        {
            submission.SoldAt = DateTime.UtcNow;
        }
        else if (status == "Rejected")
        {
            submission.ApprovedAt = null;
            submission.SoldAt = null;
            submission.ReviewComment = Clean(reviewComment) ?? "Rejected by admin after review.";
        }
        else
        {
            submission.ApprovedAt = null;
            submission.SoldAt = null;
            submission.ReviewComment = null;
        }

        await _db.SaveChangesAsync();
        TempData["Message"] = $"{submission.Title} is now {status}.";
        return RedirectToAction(nameof(Review), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(Guid id)
    {
        var submission = await _db.PostAdSubmissions.FindAsync(id);
        if (submission is null) return NotFound();
        if (submission.Status != "Sold") return BadRequest("Only sold properties can be deleted.");

        _db.PostAdSubmissions.Remove(submission);
        await _db.SaveChangesAsync();
        TempData["Message"] = "Property and its images were deleted.";
        return RedirectToAction(nameof(Submissions));
    }

    public async Task<IActionResult> ExportReport()
    {
        Response.ContentType = "text/csv; charset=utf-8";
        Response.Headers.ContentDisposition = $"attachment; filename=stm-property-report-{DateTime.UtcNow:yyyyMMdd}.csv";

        await using var writer = new StreamWriter(
            Response.Body,
            new UTF8Encoding(encoderShouldEmitUTF8Identifier: true),
            bufferSize: 16 * 1024,
            leaveOpen: true);
        await writer.WriteLineAsync("Id,Title,Owner,Phone,Location,Type,Status,Views,Submitted,Approved,Sold");

        var rows = _db.PostAdSubmissions.AsNoTracking()
            .OrderByDescending(x => x.CreatedAt)
            .Select(x => new
            {
                x.Id, x.Title, x.Name, x.Phone, x.Location, x.AdType, x.Status,
                x.ViewCount, x.CreatedAt, x.ApprovedAt, x.SoldAt
            })
            .AsAsyncEnumerable();

        await foreach (var x in rows.WithCancellation(HttpContext.RequestAborted))
        {
            await writer.WriteLineAsync(string.Join(',',
                Csv(x.Id.ToString()), Csv(x.Title), Csv(x.Name), Csv(x.Phone), Csv(x.Location), Csv(x.AdType),
                Csv(x.Status), x.ViewCount.ToString(CultureInfo.InvariantCulture), Csv(x.CreatedAt.ToString("O")),
                Csv(x.ApprovedAt?.ToString("O")), Csv(x.SoldAt?.ToString("O"))));
        }

        await writer.FlushAsync(HttpContext.RequestAborted);
        return new EmptyResult();
    }

    private async Task AddUploadedImagesAsync(PostAdSubmission submission)
    {
        var maxImages = Math.Clamp(_configuration.GetValue<int>("Database:MaxImagesPerProperty"), 1, 10);
        var maxImageBytes = _configuration.GetValue<long>("Database:MaxImageBytes");
        var allowedImageTypes = _configuration.GetSection("Database:AllowedImageContentTypes").Get<string[]>()
            ?.ToHashSet(StringComparer.OrdinalIgnoreCase) ?? [];
        var files = Request.Form.Files
            .Where(x => x.Name == "images" && x.Length > 0)
            .Take(Math.Max(0, maxImages - submission.ImagesCount))
            .ToList();
        if (files.Count == 0) return;

        short nextIndex = (short)submission.ImagesCount;
        foreach (var file in files)
        {
            ImageUploadReader.Validate(file, maxImageBytes, allowedImageTypes);
            _db.PostAdImages.Add(new PostAdImage
            {
                PostAdSubmissionId = submission.Id,
                ImageIndex = nextIndex++,
                FileName = Path.GetFileName(file.FileName),
                ContentType = file.ContentType,
                Data = await ImageUploadReader.ReadAsync(file, HttpContext.RequestAborted)
            });
        }

        submission.ImagesCount = nextIndex;
    }

    private async Task ReindexImagesAsync(PostAdSubmission submission)
    {
        var images = await _db.PostAdImages
            .Where(x => x.PostAdSubmissionId == submission.Id)
            .OrderBy(x => x.ImageIndex)
            .ThenBy(x => x.CreatedAt)
            .ToListAsync();

        for (short i = 0; i < images.Count; i++)
            images[i].ImageIndex = i;

        submission.ImagesCount = images.Count;
        await _db.SaveChangesAsync();
    }

    private static string Csv(string? value) => $"\"{(value ?? string.Empty).Replace("\"", "\"\"")}\"";
    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    private static string CleanRequired(string value) => value.Trim();
    private static string? CleanOptional(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static string GetRootMessage(Exception ex)
    {
        while (ex.InnerException is not null) ex = ex.InnerException;
        return ex.Message;
    }

    private void ClearAdminOnlyIgnoredModelState()
    {
        ModelState.Remove(nameof(AdminEditPropertyViewModel.Amenities));
        ModelState.Remove(nameof(AdminEditPropertyViewModel.Consent));
        ModelState.Remove(nameof(AdminEditPropertyViewModel.ImagesCount));
    }

    private async Task<IActionResult> EditViewWithCurrentImagesAsync(Guid id, AdminEditPropertyViewModel model)
    {
        var location = await _db.PostAdSubmissions.AsNoTracking()
            .Where(x => x.Id == id)
            .Select(x => x.Location)
            .FirstOrDefaultAsync();
        await LoadAgentOptionsAsync(location ?? model.Location);
        model.ImagesCount = await _db.PostAdSubmissions.AsNoTracking()
            .Where(x => x.Id == id)
            .Select(x => x.ImagesCount)
            .FirstOrDefaultAsync();
        return View(model);
    }

    private static AdminEditPropertyViewModel ToEditModel(PostAdSubmission x) => new()
    {
        Id = x.Id,
        Name = x.Name,
        Phone = x.Phone,
        Email = x.Email,
        OwnerType = x.OwnerType,
        AdType = x.AdType,
        PropertyType = x.PropertyType,
        Title = x.Title,
        Price = x.Price,
        Location = x.Location,
        Address = x.Address,
        LandArea = x.LandArea,
        LandAreaUnit = x.LandAreaUnit,
        BuiltupArea = x.BuiltupArea,
        BuiltupAreaUnit = x.BuiltupAreaUnit,
        Bedrooms = x.Bedrooms,
        Bathrooms = x.Bathrooms,
        Facing = x.Facing,
        PropertyAge = x.PropertyAge,
        RoadWidth = x.RoadWidth,
        Availability = x.Availability,
        Deposit = x.Deposit,
        RentalPreference = x.RentalPreference,
        WaterSource = x.WaterSource,
        CropSoil = x.CropSoil,
        SuitableFor = x.SuitableFor,
        CommercialFacilities = x.CommercialFacilities,
        Approval = x.Approval,
        Utilities = x.Utilities,
        AmenitiesText = x.Amenities ?? string.Empty,
        YoutubeUrl = x.YoutubeUrl,
        InstagramUrl = x.InstagramUrl,
        HomeTour = x.HomeTour,
        HomeTourNotes = x.HomeTourNotes,
        Description = x.Description,
        Consent = x.Consent,
        ImagesCount = x.ImagesCount,
        AssignedAgentId = x.AssignedAgentId,
        AssignedAgentIds = x.AgentAssignments.Select(a => a.AgentRegistrationId)
            .Concat(x.AssignedAgentId.HasValue ? [x.AssignedAgentId.Value] : [])
            .Distinct()
            .ToList()
    };

    private static AdminEditAgentViewModel ToEditAgentModel(AgentRegistration x) => new()
    {
        Id = x.Id,
        UserId = x.UserId,
        Name = x.Name,
        Phone = x.Phone,
        Email = x.Email,
        AgentType = x.AgentType,
        PropertySpecialization = x.PropertySpecialization,
        AgencyName = x.AgencyName,
        ExperienceYears = x.ExperienceYears,
        ServiceArea = x.ServiceArea,
        ReraNumber = x.ReraNumber,
        Message = x.Message,
        Status = x.Status
    };

    private async Task LoadAgentOptionsAsync(string? propertyLocation = null)
    {
        var agents = await _db.AgentRegistrations.AsNoTracking()
            .Where(x => x.Status == "Approved")
            .OrderBy(x => x.Name)
            .ThenBy(x => x.AgencyName)
            .ToListAsync();
        var normalizedLocation = Clean(propertyLocation)?.ToLowerInvariant();
        ViewBag.Agents = string.IsNullOrWhiteSpace(normalizedLocation)
            ? agents
            : agents
                .OrderByDescending(x => AgentMatchesLocation(x, normalizedLocation))
                .ThenBy(x => x.Name)
                .ThenBy(x => x.AgencyName)
                .ToList();
    }

    private static bool AgentMatchesLocation(AgentRegistration agent, string normalizedLocation)
    {
        if (string.IsNullOrWhiteSpace(agent.ServiceArea)) return false;
        var serviceAreas = agent.ServiceArea
            .Split([',', ';', '|', '/', '\n', '\r'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(x => x.ToLowerInvariant());
        return serviceAreas.Any(area => normalizedLocation.Contains(area) || area.Contains(normalizedLocation));
    }

    private async Task SyncPropertyAgentAssignmentsAsync(Guid propertyId, IReadOnlyCollection<Guid> assignedAgentIds)
    {
        var selected = assignedAgentIds.ToHashSet();
        if (selected.Count == 0)
        {
            await _db.PropertyAgentAssignments
                .Where(x => x.PropertyId == propertyId)
                .ExecuteDeleteAsync();
            return;
        }

        await _db.PropertyAgentAssignments
            .Where(x => x.PropertyId == propertyId && !selected.Contains(x.AgentRegistrationId))
            .ExecuteDeleteAsync();

        var existing = await _db.PropertyAgentAssignments.AsNoTracking()
            .Where(x => x.PropertyId == propertyId)
            .Select(x => x.AgentRegistrationId)
            .ToListAsync();

        var existingSet = existing.ToHashSet();
        foreach (var agentId in selected.Where(x => !existingSet.Contains(x)))
        {
            _db.PropertyAgentAssignments.Add(new PropertyAgentAssignment
            {
                PropertyId = propertyId,
                AgentRegistrationId = agentId
            });
        }

        await _db.SaveChangesAsync();
    }

    private async Task<IActionResult> ChangeAgentStatus(Guid id, string status, string? returnUrl = null)
    {
        if (!ValidAgentStatuses.Contains(status, StringComparer.OrdinalIgnoreCase)) return BadRequest();

        var agent = await _db.AgentRegistrations.FirstOrDefaultAsync(x => x.Id == id);
        if (agent is null) return NotFound();

        agent.Status = status;
        if (status == "Approved") await PromoteAgentUserAsync(agent);

        await _db.SaveChangesAsync();
        TempData["Message"] = $"{agent.Name} is now {status}.";
        if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
            return LocalRedirect(returnUrl);

        return RedirectToAction(nameof(Agents));
    }

    private async Task PromoteAgentUserAsync(AgentRegistration agent)
    {
        if (!agent.UserId.HasValue) return;

        var user = await _db.Users.FirstOrDefaultAsync(x => x.Id == agent.UserId.Value);
        if (user is not null) user.UserType = "Agent";

        if (!await _db.UserRoles.AnyAsync(x => x.UserId == agent.UserId.Value && x.RoleName == "Agent"))
            _db.UserRoles.Add(new UserRole { UserId = agent.UserId.Value, RoleName = "Agent" });
    }

    private async Task EnsurePropertyAgentAssignmentSchemaAsync()
    {
        await _db.Database.ExecuteSqlRawAsync(@"
            CREATE TABLE IF NOT EXISTS property_agent_assignments (
                id uuid PRIMARY KEY,
                propertyid uuid NOT NULL,
                agentregistrationid uuid NOT NULL,
                assignedat timestamptz NOT NULL DEFAULT now()
            );
            CREATE UNIQUE INDEX IF NOT EXISTS ix_property_agent_assignments_property_agent ON property_agent_assignments (propertyid, agentregistrationid);
            CREATE INDEX IF NOT EXISTS ix_property_agent_assignments_propertyid ON property_agent_assignments (propertyid);
            CREATE INDEX IF NOT EXISTS ix_property_agent_assignments_agentregistrationid ON property_agent_assignments (agentregistrationid);
        ");
    }

    private async Task EnsureLeadAssignmentSchemaAsync()
    {
        await _db.Database.ExecuteSqlRawAsync(@"
            ALTER TABLE property_enquiries ADD COLUMN IF NOT EXISTS assignedagentid uuid;
            ALTER TABLE site_visit_requests ADD COLUMN IF NOT EXISTS assignedagentid uuid;
            CREATE INDEX IF NOT EXISTS ix_property_enquiries_assignedagentid ON property_enquiries (assignedagentid);
            CREATE INDEX IF NOT EXISTS ix_site_visit_requests_assignedagentid ON site_visit_requests (assignedagentid);
        ");
    }
}
