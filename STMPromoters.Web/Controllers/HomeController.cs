using System.ComponentModel.DataAnnotations;
using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using STMPromoters.Web.Data;
using STMPromoters.Web.Models;
using System.Collections.Generic;
using System.Data.Common;
using System.IO;
using System.Linq;
using Microsoft.EntityFrameworkCore;

namespace STMPromoters.Web.Controllers;

public class HomeController : Controller
{
    private readonly IConfiguration _configuration;
    private readonly AppDbContext _db;

    public HomeController(IConfiguration configuration, AppDbContext db)
    {
        _configuration = configuration;
        _db = db;
    }

    public IActionResult Index()
    {
        return View();
    }

    public async Task<IActionResult> PropertyList(string? type = null, string? location = null)
    {
        var query = _db.PostAdSubmissions.AsNoTracking().Where(x => x.Status == "Approved");
        if (!string.IsNullOrWhiteSpace(type))
            query = query.Where(x => x.AdType == type);
        if (!string.IsNullOrWhiteSpace(location))
        {
            var term = location.Trim().ToLower();
            query = query.Where(x => x.Location.ToLower().Contains(term));
        }

        ViewBag.Type = type;
        ViewBag.Location = location;
        return View(await query.OrderByDescending(x => x.ApprovedAt ?? x.CreatedAt).ToListAsync());
    }

    public IActionResult Contact()
    {
        return View();
    }

    public IActionResult PostAd()
    {
        ViewBag.PostAdFormOptions = _configuration
            .GetSection("PostAdForm")
            .Get<PostAdFormOptions>() ?? new PostAdFormOptions();

        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SubmitPostAd([FromForm] PostAdSubmissionViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(new { errors = ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage) });
        }

        if (string.IsNullOrWhiteSpace(model.Phone) || !System.Text.RegularExpressions.Regex.IsMatch(model.Phone, @"^(\+91[\-\s]?)?[0-9]{10}$"))
        {
            ModelState.AddModelError(nameof(model.Phone), "Please enter a valid phone number.");
            return BadRequest(new { errors = new[] { "Please enter a valid phone number." } });
        }

        if (!string.IsNullOrWhiteSpace(model.Email) && !new EmailAddressAttribute().IsValid(model.Email))
        {
            ModelState.AddModelError(nameof(model.Email), "Please enter a valid email address.");
            return BadRequest(new { errors = new[] { "Please enter a valid email address." } });
        }

        if (model.Consent != true)
        {
            ModelState.AddModelError(nameof(model.Consent), "Consent is required.");
            return BadRequest(new { errors = new[] { "Consent is required." } });
        }

        try
        {
            var submission = new PostAdSubmission
            {
                Name = model.Name.Trim(),
                Phone = model.Phone.Trim(),
                Email = string.IsNullOrWhiteSpace(model.Email) ? null : model.Email.Trim(),
                OwnerType = string.IsNullOrWhiteSpace(model.OwnerType) ? null : model.OwnerType.Trim(),
                AdType = model.AdType.Trim(),
                PropertyType = model.PropertyType.Trim(),
                Title = model.Title.Trim(),
                Price = model.Price.Trim(),
                Location = model.Location.Trim(),
                Address = string.IsNullOrWhiteSpace(model.Address) ? null : model.Address.Trim(),
                LandArea = model.LandArea,
                LandAreaUnit = string.IsNullOrWhiteSpace(model.LandAreaUnit) ? null : model.LandAreaUnit.Trim(),
                BuiltupArea = model.BuiltupArea,
                BuiltupAreaUnit = string.IsNullOrWhiteSpace(model.BuiltupAreaUnit) ? null : model.BuiltupAreaUnit.Trim(),
                Bedrooms = string.IsNullOrWhiteSpace(model.Bedrooms) ? null : model.Bedrooms.Trim(),
                Bathrooms = string.IsNullOrWhiteSpace(model.Bathrooms) ? null : model.Bathrooms.Trim(),
                Facing = string.IsNullOrWhiteSpace(model.Facing) ? "Unknown" : model.Facing.Trim(),
                PropertyAge = string.IsNullOrWhiteSpace(model.PropertyAge) ? null : model.PropertyAge.Trim(),
                RoadWidth = string.IsNullOrWhiteSpace(model.RoadWidth) ? null : model.RoadWidth.Trim(),
                Availability = string.IsNullOrWhiteSpace(model.Availability) ? null : model.Availability.Trim(),
                Deposit = string.IsNullOrWhiteSpace(model.Deposit) ? null : model.Deposit.Trim(),
                RentalPreference = string.IsNullOrWhiteSpace(model.RentalPreference) ? null : model.RentalPreference.Trim(),
                WaterSource = string.IsNullOrWhiteSpace(model.WaterSource) ? null : model.WaterSource.Trim(),
                CropSoil = string.IsNullOrWhiteSpace(model.CropSoil) ? null : model.CropSoil.Trim(),
                SuitableFor = string.IsNullOrWhiteSpace(model.SuitableFor) ? null : model.SuitableFor.Trim(),
                CommercialFacilities = string.IsNullOrWhiteSpace(model.CommercialFacilities) ? null : model.CommercialFacilities.Trim(),
                Approval = string.IsNullOrWhiteSpace(model.Approval) ? null : model.Approval.Trim(),
                Utilities = string.IsNullOrWhiteSpace(model.Utilities) ? null : model.Utilities.Trim(),
                Amenities = model.Amenities is null ? null : string.Join(",", model.Amenities),
                YoutubeUrl = string.IsNullOrWhiteSpace(model.YoutubeUrl) ? null : model.YoutubeUrl.Trim(),
                InstagramUrl = string.IsNullOrWhiteSpace(model.InstagramUrl) ? null : model.InstagramUrl.Trim(),
                HomeTour = string.IsNullOrWhiteSpace(model.HomeTour) ? null : model.HomeTour.Trim(),
                HomeTourNotes = string.IsNullOrWhiteSpace(model.HomeTourNotes) ? null : model.HomeTourNotes.Trim(),
                Description = model.Description.Trim(),
                Consent = model.Consent,
                ImagesCount = 0,
                Status = "Pending"
            };

            _db.PostAdSubmissions.Add(submission);
            await _db.SaveChangesAsync();

            // Handle up to 5 uploaded images
            var files = Request.Form.Files.Take(5).ToList();
            var images = new List<PostAdImage>();
            short idx = 0;
            foreach (var file in files)
            {
                if (file == null || file.Length == 0) continue;
                using var ms = new MemoryStream();
                await file.CopyToAsync(ms);
                images.Add(new PostAdImage
                {
                    PostAdSubmissionId = submission.Id,
                    ImageIndex = idx++,
                    FileName = Path.GetFileName(file.FileName),
                    ContentType = file.ContentType,
                    Data = ms.ToArray()
                });
            }

            if (images.Count > 0)
            {
                _db.PostAdImages.AddRange(images);
                submission.ImagesCount = images.Count;
                await _db.SaveChangesAsync();
            }

            return Ok(new { success = true, message = "Your ad has been submitted successfully.", id = submission.Id, images = images.Count });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { success = false, message = "Unable to save the ad right now.", error = ex.Message });
        }
    }

    public async Task<IActionResult> PropertyDetail(Guid id)
    {
        var property = await _db.PostAdSubmissions.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id && x.Status == "Approved");
        if (property is null) return NotFound();

        await _db.PostAdSubmissions.Where(x => x.Id == id)
            .ExecuteUpdateAsync(update => update.SetProperty(x => x.ViewCount, x => x.ViewCount + 1));
        property.ViewCount++;
        return View(property);
    }

    [HttpGet]
    public async Task<IActionResult> PropertyImage(Guid propertyId, short index = 0)
    {
        var image = await _db.PostAdImages.AsNoTracking()
            .Where(x => x.PostAdSubmissionId == propertyId && x.ImageIndex == index &&
                        x.PostAdSubmission != null && x.PostAdSubmission.Status == "Approved")
            .Select(x => new { x.Data, x.ContentType })
            .FirstOrDefaultAsync();

        return image is null ? NotFound() : File(image.Data, image.ContentType ?? "application/octet-stream");
    }

    public IActionResult Privacy()
    {
        return View();
    }

    // Temporary diagnostic endpoint - lists tables in public schema
    [Authorize(Roles = "Admin")]
    public IActionResult DbTables()
    {
        var tables = new List<string>();
        var conn = _db.Database.GetDbConnection();
        try
        {
            conn.Open();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "SELECT tablename FROM pg_tables WHERE schemaname='public' ORDER BY tablename";
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                tables.Add(reader.GetString(0));
            }
        }
        finally
        {
            conn.Close();
        }

        return Json(tables);
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
