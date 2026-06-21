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

namespace STMPromoters.Web.Controllers;

[Authorize]
public class AdminController : Controller
{
    private static readonly string[] ValidStatuses = ["Pending", "Approved", "Sold"];
    private readonly AppDbContext _db;
    private readonly IPasswordHasher<AdminAccount> _passwordHasher;

    public AdminController(AppDbContext db, IPasswordHasher<AdminAccount> passwordHasher)
    {
        _db = db;
        _passwordHasher = passwordHasher;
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

    public async Task<IActionResult> Submissions(string? status = null, string? search = null)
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
        return View(await query.OrderByDescending(x => x.CreatedAt).ToListAsync());
    }

    public async Task<IActionResult> Review(Guid id)
    {
        var submission = await _db.PostAdSubmissions.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id);
        return submission is null ? NotFound() : View(submission);
    }

    [HttpGet]
    public async Task<IActionResult> Edit(Guid id)
    {
        var x = await _db.PostAdSubmissions.AsNoTracking().FirstOrDefaultAsync(p => p.Id == id);
        if (x is null) return NotFound();

        return View(new AdminEditPropertyViewModel
        {
            Id = x.Id, Name = x.Name, Phone = x.Phone, Email = x.Email, OwnerType = x.OwnerType,
            AdType = x.AdType, PropertyType = x.PropertyType, Title = x.Title, Price = x.Price,
            Location = x.Location, Address = x.Address, LandArea = x.LandArea, LandAreaUnit = x.LandAreaUnit,
            BuiltupArea = x.BuiltupArea, BuiltupAreaUnit = x.BuiltupAreaUnit, Bedrooms = x.Bedrooms,
            Bathrooms = x.Bathrooms, Facing = x.Facing, PropertyAge = x.PropertyAge, RoadWidth = x.RoadWidth,
            Availability = x.Availability, Deposit = x.Deposit, RentalPreference = x.RentalPreference,
            WaterSource = x.WaterSource, CropSoil = x.CropSoil, SuitableFor = x.SuitableFor,
            CommercialFacilities = x.CommercialFacilities, Approval = x.Approval, Utilities = x.Utilities,
            AmenitiesText = x.Amenities ?? string.Empty, YoutubeUrl = x.YoutubeUrl, InstagramUrl = x.InstagramUrl,
            HomeTour = x.HomeTour, HomeTourNotes = x.HomeTourNotes, Description = x.Description, Consent = x.Consent,
            ImagesCount = x.ImagesCount
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(Guid id, AdminEditPropertyViewModel model)
    {
        if (id != model.Id) return BadRequest();
        if (!ModelState.IsValid) return View(model);

        var x = await _db.PostAdSubmissions.FindAsync(id);
        if (x is null) return NotFound();

        x.Name = model.Name.Trim();
        x.Phone = model.Phone.Trim();
        x.Email = Clean(model.Email);
        x.OwnerType = Clean(model.OwnerType);
        x.AdType = model.AdType.Trim();
        x.PropertyType = model.PropertyType.Trim();
        x.Title = model.Title.Trim();
        x.Price = model.Price.Trim();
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

        await AddUploadedImagesAsync(x);
        await _db.SaveChangesAsync();
        TempData["Message"] = "Property record updated successfully.";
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

    private async Task<IActionResult> ChangeStatus(Guid id, string status)
    {
        var submission = await _db.PostAdSubmissions.FindAsync(id);
        if (submission is null) return NotFound();

        submission.Status = status;
        if (status == "Approved")
        {
            submission.ApprovedAt ??= DateTime.UtcNow;
            submission.SoldAt = null;
        }
        else if (status == "Sold")
        {
            submission.SoldAt = DateTime.UtcNow;
        }
        else
        {
            submission.ApprovedAt = null;
            submission.SoldAt = null;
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

    public async Task<FileResult> ExportReport()
    {
        var rows = await _db.PostAdSubmissions.AsNoTracking().OrderByDescending(x => x.CreatedAt).ToListAsync();
        var csv = new StringBuilder("Id,Title,Owner,Phone,Location,Type,Status,Views,Submitted,Approved,Sold\r\n");
        foreach (var x in rows)
        {
            csv.AppendLine(string.Join(',',
                Csv(x.Id.ToString()), Csv(x.Title), Csv(x.Name), Csv(x.Phone), Csv(x.Location), Csv(x.AdType),
                Csv(x.Status), x.ViewCount.ToString(CultureInfo.InvariantCulture), Csv(x.CreatedAt.ToString("O")),
                Csv(x.ApprovedAt?.ToString("O")), Csv(x.SoldAt?.ToString("O"))));
        }

        return File(Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(csv.ToString())).ToArray(),
            "text/csv", $"stm-property-report-{DateTime.UtcNow:yyyyMMdd}.csv");
    }

    private async Task AddUploadedImagesAsync(PostAdSubmission submission)
    {
        var files = Request.Form.Files
            .Where(x => x.Name == "images" && x.Length > 0)
            .Take(Math.Max(0, 5 - submission.ImagesCount))
            .ToList();
        if (files.Count == 0) return;

        short nextIndex = (short)submission.ImagesCount;
        foreach (var file in files)
        {
            using var ms = new MemoryStream();
            await file.CopyToAsync(ms);
            _db.PostAdImages.Add(new PostAdImage
            {
                PostAdSubmissionId = submission.Id,
                ImageIndex = nextIndex++,
                FileName = Path.GetFileName(file.FileName),
                ContentType = file.ContentType,
                Data = ms.ToArray()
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
}
