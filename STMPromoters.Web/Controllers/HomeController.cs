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
using System.Text.RegularExpressions;
using System.Text.Json.Serialization;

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

    [HttpGet("/api/properties")]
    public async Task<IActionResult> ApprovedProperties(
        string? type = null,
        string? location = null,
        string? transaction = null,
        decimal? min_price = null,
        decimal? max_price = null,
        int? bedrooms = null,
        string? facing = null,
        string? approved = null,
        string? sort_by = null,
        string? order = null,
        int page = 1,
        int limit = 9)
    {
        var query = _db.PostAdSubmissions.AsNoTracking().Where(x => x.Status == "Approved");

        if (!string.IsNullOrWhiteSpace(type))
            query = query.Where(x => x.PropertyType == type);
        if (!string.IsNullOrWhiteSpace(transaction))
            query = query.Where(x => x.AdType == transaction);
        if (!string.IsNullOrWhiteSpace(location))
        {
            var term = location.Trim().ToLower();
            query = query.Where(x => x.Location.ToLower().Contains(term));
        }
        if (bedrooms.HasValue)
            query = query.Where(x => x.Bedrooms != null && x.Bedrooms.StartsWith(bedrooms.Value.ToString()));
        if (!string.IsNullOrWhiteSpace(facing))
            query = query.Where(x => x.Facing == facing);
        if (!string.IsNullOrWhiteSpace(approved))
        {
            var term = approved.Trim().ToLower();
            query = query.Where(x => x.Approval != null && x.Approval.ToLower().Contains(term));
        }

        var records = await query.ToListAsync();
        var properties = records.Select(ToPropertyDto);

        if (min_price.HasValue)
            properties = properties.Where(x => x.Price >= min_price.Value);
        if (max_price.HasValue)
            properties = properties.Where(x => x.Price <= max_price.Value);

        properties = (sort_by, order) switch
        {
            ("price", "asc") => properties.OrderBy(x => x.Price),
            ("price", "desc") => properties.OrderByDescending(x => x.Price),
            ("views", _) => properties.OrderByDescending(x => x.Views),
            _ => properties.OrderByDescending(x => x.CreatedAt)
        };

        page = Math.Max(page, 1);
        limit = Math.Clamp(limit, 1, 24);
        var filtered = properties.ToList();
        var paged = filtered.Skip((page - 1) * limit).Take(limit).ToList();
        return Json(new { properties = paged, total = filtered.Count, page, limit });
    }

    [HttpGet("/api/properties/{id:guid}")]
    public async Task<IActionResult> ApprovedProperty(Guid id)
    {
        var property = await _db.PostAdSubmissions.AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == id && x.Status == "Approved");

        return property is null ? NotFound() : Json(ToPropertyDto(property));
    }

    public async Task<IActionResult> PropertyList(
        string? type = null,
        string? transaction = null,
        string? propertyType = null,
        string? location = null,
        decimal? minPrice = null,
        decimal? maxPrice = null,
        int? bedrooms = null,
        string? approved = null,
        string? facing = null,
        string? sortBy = null)
    {
        var formOptions = _configuration
            .GetSection("PostAdForm")
            .Get<PostAdFormOptions>() ?? new PostAdFormOptions();
        if (!string.IsNullOrWhiteSpace(type))
        {
            if (formOptions.AdTypes.Contains(type))
                transaction ??= type;
            else
                propertyType ??= type;
        }

        var query = _db.PostAdSubmissions.AsNoTracking().Where(x => x.Status == "Approved");
        if (!string.IsNullOrWhiteSpace(transaction))
            query = query.Where(x => x.AdType == transaction);
        if (!string.IsNullOrWhiteSpace(propertyType))
            query = query.Where(x => x.PropertyType == propertyType);
        if (!string.IsNullOrWhiteSpace(location))
        {
            var term = location.Trim().ToLower();
            query = query.Where(x => x.Location.ToLower().Contains(term));
        }
        if (bedrooms.HasValue)
            query = query.Where(x => x.Bedrooms != null && x.Bedrooms.StartsWith(bedrooms.Value.ToString()));
        if (!string.IsNullOrWhiteSpace(approved))
        {
            var term = approved.Trim().ToLower();
            query = query.Where(x => x.Approval != null && x.Approval.ToLower().Contains(term));
        }
        if (!string.IsNullOrWhiteSpace(facing))
            query = query.Where(x => x.Facing == facing);

        var properties = await query.ToListAsync();
        if (minPrice.HasValue)
            properties = properties.Where(x => ParsePrice(x.Price) >= minPrice.Value * 100000).ToList();
        if (maxPrice.HasValue)
            properties = properties.Where(x => ParsePrice(x.Price) <= maxPrice.Value * 100000).ToList();

        properties = sortBy switch
        {
            "price_asc" => properties.OrderBy(x => ParsePrice(x.Price)).ToList(),
            "price_desc" => properties.OrderByDescending(x => ParsePrice(x.Price)).ToList(),
            "views" => properties.OrderByDescending(x => x.ViewCount).ToList(),
            _ => properties.OrderByDescending(x => x.ApprovedAt ?? x.CreatedAt).ToList()
        };

        ViewBag.PostAdFormOptions = formOptions;
        ViewBag.Transaction = transaction;
        ViewBag.PropertyType = propertyType;
        ViewBag.Location = location;
        ViewBag.MinPrice = minPrice;
        ViewBag.MaxPrice = maxPrice;
        ViewBag.Bedrooms = bedrooms;
        ViewBag.Approved = approved;
        ViewBag.Facing = facing;
        ViewBag.SortBy = sortBy;
        return View(properties);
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

    private PropertyPreviewDto ToPropertyDto(PostAdSubmission x)
    {
        var price = ParsePrice(x.Price);
        var area = x.BuiltupArea ?? x.LandArea;
        var areaUnit = x.BuiltupArea.HasValue ? x.BuiltupAreaUnit : x.LandAreaUnit;
        var approval = x.Approval ?? string.Empty;
        var createdAt = x.ApprovedAt ?? x.CreatedAt;

        return new PropertyPreviewDto(
            x.Id,
            x.Title,
            x.Location,
            x.Address,
            price,
            x.Price,
            string.Empty,
            area,
            areaUnit,
            ParseFirstNumber(x.Bedrooms),
            x.PropertyType,
            x.AdType,
            approval.Contains("DTCP", StringComparison.OrdinalIgnoreCase),
            approval.Contains("CMDA", StringComparison.OrdinalIgnoreCase),
            x.Approval,
            x.Facing,
            x.AdType,
            x.Description,
            x.ViewCount,
            SplitAmenities(x.Amenities),
            "STM Promoters",
            "+91 94428 68876",
            x.ImagesCount > 0 ? Url.Action(nameof(PropertyImage), new { propertyId = x.Id, index = 0 }) : null,
            Url.Action(nameof(PropertyDetail), new { id = x.Id }),
            createdAt,
            createdAt);
    }

    private static decimal ParsePrice(string value)
    {
        if (string.IsNullOrWhiteSpace(value)) return 0;

        var normalized = value.ToLowerInvariant().Replace(",", string.Empty);
        var match = Regex.Match(normalized, @"\d+(\.\d+)?");
        if (!match.Success || !decimal.TryParse(match.Value, out var amount)) return 0;

        if (normalized.Contains("cr") || normalized.Contains("crore"))
            return amount * 10000000;
        if (normalized.Contains("lakh") || normalized.Contains("lac") || Regex.IsMatch(normalized, @"\d+(\.\d+)?\s*l\b"))
            return amount * 100000;

        return amount;
    }

    private static int? ParseFirstNumber(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;
        var match = Regex.Match(value, @"\d+");
        return match.Success && int.TryParse(match.Value, out var result) ? result : null;
    }

    private static string[] SplitAmenities(string? value) =>
        string.IsNullOrWhiteSpace(value)
            ? []
            : value.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

    private sealed record PropertyPreviewDto(
        [property: JsonPropertyName("id")] Guid Id,
        [property: JsonPropertyName("title")] string Title,
        [property: JsonPropertyName("location")] string Location,
        [property: JsonPropertyName("address")] string? Address,
        [property: JsonPropertyName("price")] decimal Price,
        [property: JsonPropertyName("price_text")] string PriceText,
        [property: JsonPropertyName("price_unit")] string PriceUnit,
        [property: JsonPropertyName("area")] decimal? Area,
        [property: JsonPropertyName("area_unit")] string? AreaUnit,
        [property: JsonPropertyName("bedrooms")] int? Bedrooms,
        [property: JsonPropertyName("type")] string Type,
        [property: JsonPropertyName("transaction")] string Transaction,
        [property: JsonPropertyName("is_dtcp")] bool IsDtcp,
        [property: JsonPropertyName("is_cmda")] bool IsCmda,
        [property: JsonPropertyName("approved")] string? Approved,
        [property: JsonPropertyName("facing")] string Facing,
        [property: JsonPropertyName("badge")] string Badge,
        [property: JsonPropertyName("description")] string Description,
        [property: JsonPropertyName("views")] int Views,
        [property: JsonPropertyName("amenities")] string[] Amenities,
        [property: JsonPropertyName("agent_name")] string AgentName,
        [property: JsonPropertyName("agent_phone")] string AgentPhone,
        [property: JsonPropertyName("image_url")] string? ImageUrl,
        [property: JsonPropertyName("detail_url")] string? DetailUrl,
        [property: JsonIgnore] DateTime CreatedAt,
        [property: JsonPropertyName("created_at")] DateTime CreatedAtJson);
}
