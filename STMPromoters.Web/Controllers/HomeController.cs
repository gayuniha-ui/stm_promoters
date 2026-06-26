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
using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using System.Text.RegularExpressions;
using System.Text.Json.Serialization;
using System.Xml.Linq;
using System.Net.Http.Json;
using STMPromoters.Web.Utilities;

namespace STMPromoters.Web.Controllers;

public class HomeController : Controller
{
    private readonly IConfiguration _configuration;
    private readonly AppDbContext _db;
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly ILogger<HomeController> _logger;

    public HomeController(
        IConfiguration configuration,
        AppDbContext db,
        IHttpClientFactory httpClientFactory,
        ILogger<HomeController> logger)
    {
        _configuration = configuration;
        _db = db;
        _httpClientFactory = httpClientFactory;
        _logger = logger;
    }

    [HttpGet("/")]
    public IActionResult Index()
    {
        return View();
    }

    [HttpGet("/robots.txt")]
    public IActionResult RobotsTxt()
    {
        var siteUrl = GetSiteUrl();
        var content = string.Join("\n", new[]
        {
            "User-agent: *",
            "Allow: /",
            "Disallow: /Admin",
            "Disallow: /Home/Privacy",
            "Disallow: /api/",
            "Disallow: /404",
            "Disallow: /500",
            "",
            "User-agent: Googlebot",
            "Allow: /",
            "",
            "User-agent: Bingbot",
            "Allow: /",
            "",
            "User-agent: GPTBot",
            "Allow: /",
            "",
            "User-agent: ChatGPT-User",
            "Allow: /",
            "",
            "User-agent: ClaudeBot",
            "Allow: /",
            "",
            $"Sitemap: {siteUrl}/sitemap.xml",
            $"Host: {siteUrl}"
        });

        return Content(content, "text/plain");
    }

    [HttpGet("/sitemap.xml")]
    public async Task<IActionResult> SitemapXml()
    {
        XNamespace ns = "http://www.sitemaps.org/schemas/sitemap/0.9";
        var siteUrl = GetSiteUrl();
        var now = DateTime.UtcNow;
        var staticPages = new (string Path, string Priority, string ChangeFrequency)[]
        {
            ("/", "1.0", "daily"),
            (Url.Action(nameof(PropertyList)) ?? "/properties", "0.9", "daily"),
            (Url.Action(nameof(PostAd)) ?? "/post-free-property-ad", "0.7", "monthly"),
            (Url.Action(nameof(AgentRegistration)) ?? "/agent-registration", "0.6", "monthly"),
            (Url.Action(nameof(About)) ?? "/about", "0.6", "monthly"),
            (Url.Action(nameof(Contact)) ?? "/contact", "0.6", "monthly")
        };

        var urls = staticPages.Select(page => new XElement(ns + "url",
            new XElement(ns + "loc", $"{siteUrl}{page.Path}"),
            new XElement(ns + "lastmod", now.ToString("yyyy-MM-dd")),
            new XElement(ns + "changefreq", page.ChangeFrequency),
            new XElement(ns + "priority", page.Priority))).ToList();

        var properties = await _db.PostAdSubmissions.AsNoTracking()
            .Where(x => x.Status == "Approved")
            .OrderByDescending(x => x.ApprovedAt ?? x.CreatedAt)
            .Select(x => new { x.Id, LastModified = x.ApprovedAt ?? x.CreatedAt })
            .Take(5000)
            .ToListAsync();

        urls.AddRange(properties.Select(property => new XElement(ns + "url",
            new XElement(ns + "loc", $"{siteUrl}{Url.Action(nameof(PropertyDetail), new { id = property.Id })}"),
            new XElement(ns + "lastmod", property.LastModified.ToUniversalTime().ToString("yyyy-MM-dd")),
            new XElement(ns + "changefreq", "weekly"),
            new XElement(ns + "priority", "0.8"))));

        var document = new XDocument(new XDeclaration("1.0", "utf-8", null), new XElement(ns + "urlset", urls));
        return Content(document.ToString(SaveOptions.DisableFormatting), "application/xml");
    }

    [HttpGet("/llms.txt")]
    [HttpGet("/ai.txt")]
    public IActionResult LlmsTxt()
    {
        var siteUrl = GetSiteUrl();
        var content = $"""
        # STM Promoters

        STM Promoters is a Coimbatore real estate business helping people buy, sell, rent, lease, and list properties including residential plots, houses, villas, apartments, commercial spaces, offices, shops, warehouses, farm houses, and agricultural land.

        Important URLs:
        - Home: {siteUrl}/
        - Property listings: {siteUrl}{Url.Action(nameof(PropertyList))}
        - Post a free property ad: {siteUrl}{Url.Action(nameof(PostAd))}
        - Agent registration: {siteUrl}{Url.Action(nameof(AgentRegistration))}
        - About: {siteUrl}{Url.Action(nameof(About))}
        - Contact: {siteUrl}{Url.Action(nameof(Contact))}
        - Sitemap: {siteUrl}/sitemap.xml

        Business details:
        - Name: STM Promoters
        - Phone: +91 9442868876
        - Email: stmpromoters@gmail.com
        - Address: Elango Street, Saravanampatti, Coimbatore, Tamil Nadu 641035, India
        - Service area: Coimbatore and nearby Tamil Nadu property markets
        """;

        return Content(content, "text/plain");
    }

    [HttpGet("/about")]
    public IActionResult About()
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
        var query = _db.PostAdSubmissions.AsNoTracking()
            .Include(x => x.AssignedAgent)
            .Where(x => x.Status == "Approved");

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

        if (min_price.HasValue)
            query = query.Where(x => x.PriceAmount >= min_price.Value);
        if (max_price.HasValue)
            query = query.Where(x => x.PriceAmount <= max_price.Value);

        query = (sort_by, order) switch
        {
            ("price", "asc") => query.OrderBy(x => x.PriceAmount),
            ("price", "desc") => query.OrderByDescending(x => x.PriceAmount),
            ("views", _) => query.OrderByDescending(x => x.ViewCount),
            _ => query.OrderByDescending(x => x.ApprovedAt ?? x.CreatedAt)
        };

        page = Math.Max(page, 1);
        limit = Math.Clamp(limit, 1, 24);
        var total = await query.CountAsync();
        var records = await query.Skip((page - 1) * limit).Take(limit).ToListAsync();
        var properties = records.Select(ToPropertyDto).ToList();
        return Json(new { properties, total, page, limit });
    }

    [HttpGet("/api/properties/{id:guid}")]
    public async Task<IActionResult> ApprovedProperty(Guid id)
    {
        var property = await _db.PostAdSubmissions.AsNoTracking()
            .Include(x => x.AssignedAgent)
            .FirstOrDefaultAsync(x => x.Id == id && x.Status == "Approved");

        return property is null ? NotFound() : Json(ToPropertyDto(property));
    }

    [HttpGet("/properties")]
    public async Task<IActionResult> PropertyList(
        string? type = null,
        string? aiQuery = null,
        string? transaction = null,
        string? propertyType = null,
        string[]? location = null,
        decimal? minPrice = null,
        decimal? maxPrice = null,
        int? bedrooms = null,
        string? approved = null,
        string? facing = null,
        string? sortBy = null,
        int page = 1)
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
        var selectedLocations = location?
            .Where(x => !string.IsNullOrWhiteSpace(x))
            .Select(x => x.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray() ?? [];

        var query = _db.PostAdSubmissions.AsNoTracking().Where(x => x.Status == "Approved");
        Dictionary<Guid, double>? semanticScores = null;
        if (!string.IsNullOrWhiteSpace(aiQuery))
        {
            try
            {
                var client = _httpClientFactory.CreateClient("SemanticSearch");
                var limit = Math.Clamp(_configuration.GetValue<int>("SemanticSearch:ResultLimit"), 1, 100);
                using var response = await client.PostAsJsonAsync("/api/semantic/properties", new { query = aiQuery.Trim(), limit });
                response.EnsureSuccessStatusCode();
                var semanticResponse = await response.Content.ReadFromJsonAsync<SemanticSearchResponse>();
                semanticScores = semanticResponse?.Results
                    .Select(result => (Parsed: Guid.TryParse(result.PropertyId, out var id), Id: id, result.Score))
                    .Where(result => result.Parsed)
                    .ToDictionary(result => result.Id, result => result.Score) ?? [];
                var semanticIds = semanticScores.Keys.ToArray();
                query = query.Where(property => semanticIds.Contains(property.Id));
                ViewBag.AiIsSemantic = true;
            }
            catch (Exception exception)
            {
                _logger.LogWarning(exception, "FastAPI semantic property search was unavailable; using lexical fallback.");
                ViewBag.AiSearchError = "Semantic search is temporarily unavailable. Showing keyword matches instead.";
            }
        }
        if (!string.IsNullOrWhiteSpace(aiQuery) && semanticScores is null)
        {
            var naturalQuery = aiQuery.Trim().ToLowerInvariant();
            var interpretedFilters = new List<string>();
            var bedroomMatch = Regex.Match(naturalQuery, @"\b(\d+)\s*(?:bhk|bed(?:room)?s?)\b");
            if (!bedrooms.HasValue && bedroomMatch.Success && int.TryParse(bedroomMatch.Groups[1].Value, out var parsedBedrooms))
            {
                bedrooms = parsedBedrooms;
                interpretedFilters.Add($"{parsedBedrooms} BHK");
            }

            var priceMatch = Regex.Match(
                naturalQuery,
                @"\b(under|below|upto|up\s+to|within|less\s+than|maximum|max|above|over|more\s+than|minimum|min)\s*(?:₹|rs\.?\s*)?(\d+(?:\.\d+)?)\s*(cr|crores?|l|lacs?|lakhs?)?\b");
            if (priceMatch.Success && decimal.TryParse(priceMatch.Groups[2].Value, out var parsedPrice))
            {
                var unit = priceMatch.Groups[3].Value;
                var amount = unit.StartsWith("cr") ? parsedPrice * 10000000m
                    : unit.StartsWith("l") ? parsedPrice * 100000m
                    : parsedPrice >= 100000m ? parsedPrice : parsedPrice * 100000m;
                if (priceMatch.Groups[1].Value is "above" or "over" or "more than" or "minimum" or "min")
                {
                    minPrice ??= amount / 100000m;
                    interpretedFilters.Add($"From ₹{amount / 100000m:0.##}L");
                }
                else
                {
                    maxPrice ??= amount / 100000m;
                    interpretedFilters.Add($"Up to ₹{amount / 100000m:0.##}L");
                }
            }

            var transactionAliases = new (string Pattern, string Value)[]
            {
                (@"\b(for\s+rent|rental|rent)\b", "Rent"),
                (@"\b(for\s+lease|lease)\b", "Lease"),
                (@"\b(looking\s+to\s+buy|want\s+to\s+buy)\b", "Looking to Buy"),
                (@"\b(for\s+sale|buy|sale|sell)\b", "Sell")
            };
            if (string.IsNullOrWhiteSpace(transaction))
            {
                var match = transactionAliases.FirstOrDefault(alias => Regex.IsMatch(naturalQuery, alias.Pattern));
                if (!string.IsNullOrEmpty(match.Value))
                {
                    transaction = match.Value;
                    interpretedFilters.Add(match.Value);
                }
            }

            var propertyAliases = new (string Pattern, string Value)[]
            {
                (@"\bfarm\s*house\b", "Farm House"), (@"\b(agricultural|farm)\s+land\b", "Agricultural Land"),
                (@"\b(apartment|flat)\b", "Apartment"), (@"\bvillas?\b", "Villa"),
                (@"\b(house|home)\b", "House"), (@"\b(residential\s+land|plots?)\b", "Residential Land / Plot"),
                (@"\bcommercial(\s+space)?\b", "Commercial Space"), (@"\b(shop|showroom)\b", "Shop / Showroom"),
                (@"\boffice(\s+space)?\b", "Office Space"),
                (@"\b(warehouse|godown)\b", "Warehouse / Godown")
            };
            if (string.IsNullOrWhiteSpace(propertyType))
            {
                var match = propertyAliases.FirstOrDefault(alias => Regex.IsMatch(naturalQuery, alias.Pattern));
                if (!string.IsNullOrEmpty(match.Value))
                {
                    propertyType = match.Value;
                    interpretedFilters.Add(match.Value);
                }
            }

            if (string.IsNullOrWhiteSpace(facing))
            {
                facing = formOptions.FacingOptions.OrderByDescending(option => option.Length)
                    .FirstOrDefault(option => Regex.IsMatch(naturalQuery, $@"\b{Regex.Escape(option.ToLowerInvariant())}(?:\s*-?\s*facing)?\b"));
                if (!string.IsNullOrWhiteSpace(facing)) interpretedFilters.Add($"{facing} facing");
            }

            if (string.IsNullOrWhiteSpace(approved))
            {
                approved = formOptions.ApprovalTypes.FirstOrDefault(option =>
                    naturalQuery.Contains(option.ToLowerInvariant().Replace(" approved", string.Empty)));
                if (!string.IsNullOrWhiteSpace(approved)) interpretedFilters.Add(approved);
            }

            if (selectedLocations.Length == 0)
            {
                var match = Regex.Match(naturalQuery,
                    @"\b(?:in|at|around|near)\s+([a-z][a-z\s]{1,40}?)(?=\s+(?:under|below|upto|up\s+to|within|above|over|with|for|facing|dtcp|cmda|rera)\b|[,.;]|$)");
                if (match.Success)
                {
                    var inferredLocation = System.Globalization.CultureInfo.CurrentCulture.TextInfo.ToTitleCase(match.Groups[1].Value.Trim());
                    selectedLocations = [inferredLocation];
                    interpretedFilters.Add(inferredLocation);
                }
            }

            var ignoredWords = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                "find", "show", "want", "need", "with", "near", "from", "for", "looking", "property", "properties",
                "under", "below", "upto", "within", "less", "than", "maximum", "above", "over", "more", "minimum",
                "lakh", "lakhs", "lac", "lacs", "crore", "crores", "bedroom", "bedrooms", "bhk", "facing",
                "sale", "sell", "buy", "rent", "rental", "lease", "villa", "villas", "house", "home", "flat",
                "apartment", "plot", "land", "residential", "commercial", "space", "shop", "showroom", "office",
                "agricultural", "farm", "warehouse", "godown", "north", "south", "east", "west", "approved",
                "dtcp", "cmda", "rera", "patta", "available", "pending", "applicable", "around"
            };
            var searchTerms = Regex.Matches(naturalQuery, @"[a-z]+")
                .Select(match => match.Value)
                .Where(word => word.Length > 2 && !ignoredWords.Contains(word))
                .Where(word => selectedLocations.Length == 0 || !selectedLocations.Any(locationTerm => locationTerm.Contains(word, StringComparison.OrdinalIgnoreCase)))
                .Distinct()
                .Take(6)
                .ToArray();

            foreach (var searchTerm in searchTerms)
            {
                var term = searchTerm;
                query = query.Where(x =>
                    x.Title.ToLower().Contains(term) ||
                    x.Location.ToLower().Contains(term) ||
                    x.PropertyType.ToLower().Contains(term) ||
                    x.Description.ToLower().Contains(term) ||
                    x.Facing.ToLower().Contains(term) ||
                    (x.Approval != null && x.Approval.ToLower().Contains(term)));
            }
            ViewBag.AiInterpretation = interpretedFilters.Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
        }
        if (!string.IsNullOrWhiteSpace(transaction))
            query = query.Where(x => x.AdType == transaction);
        if (!string.IsNullOrWhiteSpace(propertyType))
            query = query.Where(x => x.PropertyType == propertyType);
        if (selectedLocations.Length > 0)
            query = query.Where(BuildLocationPredicate(selectedLocations));
        if (bedrooms.HasValue)
            query = query.Where(x => x.Bedrooms != null && x.Bedrooms.StartsWith(bedrooms.Value.ToString()));
        if (!string.IsNullOrWhiteSpace(approved))
        {
            var term = approved.Trim().ToLower();
            query = query.Where(x => x.Approval != null && x.Approval.ToLower().Contains(term));
        }
        if (!string.IsNullOrWhiteSpace(facing))
            query = query.Where(x => x.Facing == facing);

        if (minPrice.HasValue)
            query = query.Where(x => x.PriceAmount >= minPrice.Value * 100000);
        if (maxPrice.HasValue)
            query = query.Where(x => x.PriceAmount <= maxPrice.Value * 100000);

        query = sortBy switch
        {
            "price_asc" => query.OrderBy(x => x.PriceAmount),
            "price_desc" => query.OrderByDescending(x => x.PriceAmount),
            "views" => query.OrderByDescending(x => x.ViewCount),
            _ => query.OrderByDescending(x => x.ApprovedAt ?? x.CreatedAt)
        };

        page = Math.Max(page, 1);
        var pageSize = Math.Clamp(_configuration.GetValue<int>("Database:PublicPageSize"), 1, 48);
        var total = await query.CountAsync();
        var totalPages = Math.Max(1, (int)Math.Ceiling(total / (double)pageSize));
        page = Math.Min(page, totalPages);
        List<PostAdSubmission> properties;
        if (semanticScores is not null && string.IsNullOrWhiteSpace(sortBy))
        {
            var filteredIds = await query.Select(property => property.Id).ToListAsync();
            var pageIds = filteredIds
                .OrderByDescending(id => semanticScores.GetValueOrDefault(id))
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToArray();
            var pageProperties = await _db.PostAdSubmissions.AsNoTracking()
                .Where(property => pageIds.Contains(property.Id))
                .ToListAsync();
            properties = pageProperties.OrderBy(property => Array.IndexOf(pageIds, property.Id)).ToList();
        }
        else
        {
            properties = await query.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();
        }

        ViewBag.PostAdFormOptions = formOptions;
        ViewBag.AiQuery = aiQuery;
        ViewBag.Transaction = transaction;
        ViewBag.PropertyType = propertyType;
        ViewBag.Location = selectedLocations;
        ViewBag.MinPrice = minPrice;
        ViewBag.MaxPrice = maxPrice;
        ViewBag.Bedrooms = bedrooms;
        ViewBag.Approved = approved;
        ViewBag.Facing = facing;
        ViewBag.SortBy = sortBy;
        ViewBag.TotalProperties = total;
        ViewBag.CurrentPage = page;
        ViewBag.TotalPages = totalPages;
        var hasFilters = !string.IsNullOrWhiteSpace(aiQuery)
            || !string.IsNullOrWhiteSpace(transaction)
            || !string.IsNullOrWhiteSpace(propertyType)
            || selectedLocations.Length > 0
            || minPrice.HasValue
            || maxPrice.HasValue
            || bedrooms.HasValue
            || !string.IsNullOrWhiteSpace(approved)
            || !string.IsNullOrWhiteSpace(facing)
            || !string.IsNullOrWhiteSpace(sortBy);
        var locationText = selectedLocations.Length == 1 ? $" in {selectedLocations[0]}" : " in Coimbatore";
        var typeText = !string.IsNullOrWhiteSpace(propertyType) ? propertyType : "Properties";
        ViewData["Title"] = page > 1
            ? $"{typeText}{locationText} - Page {page}"
            : $"{typeText}{locationText}";
        ViewData["MetaDescription"] = hasFilters
            ? $"Browse {total} matching {typeText.ToLowerInvariant()} listings{locationText} from STM Promoters with verified details, photos, prices, approvals, and local support."
            : "Browse approved Coimbatore property listings from STM Promoters, including plots, villas, houses, apartments, rentals, commercial spaces, and agricultural land.";
        ViewData["MetaKeywords"] = $"{typeText}, plots for sale in Coimbatore, DTCP approved plots, RERA approved plots, residential plots, commercial land, villas, investment property";
        ViewData["CanonicalPath"] = page > 1 ? Url.Action(nameof(PropertyList), new { page }) : Url.Action(nameof(PropertyList));
        if (hasFilters)
        {
            ViewData["CanonicalPath"] = Url.Action(nameof(PropertyList));
            ViewData["Robots"] = "noindex, follow";
        }
        if (!hasFilters && page > 1)
            ViewData["PreviousPageUrl"] = $"{GetSiteUrl()}{Url.Action(nameof(PropertyList), new { page = page - 1 })}";
        if (!hasFilters && page < totalPages)
            ViewData["NextPageUrl"] = $"{GetSiteUrl()}{Url.Action(nameof(PropertyList), new { page = page + 1 })}";
        return View(properties);
    }

    [HttpGet("/contact")]
    public IActionResult Contact()
    {
        return View();
    }

    [HttpGet("/agent-registration")]
    public IActionResult AgentRegistration()
    {
        return View(new AgentRegistration());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AgentRegistration(AgentRegistration model)
    {
        if (!ModelState.IsValid)
        {
            if (Request.Headers.XRequestedWith == "XMLHttpRequest")
                return BadRequest(new { errors = ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage) });
            return View(model);
        }

        model.Id = Guid.NewGuid();
        model.Name = model.Name.Trim();
        model.Phone = model.Phone.Trim();
        model.Email = model.Email.Trim();
        model.AgentType = model.AgentType.Trim();
        model.PropertySpecialization = model.PropertySpecialization.Trim();
        model.AgencyName = string.IsNullOrWhiteSpace(model.AgencyName) ? null : model.AgencyName.Trim();
        model.ServiceArea = model.ServiceArea.Trim();
        model.ReraNumber = string.IsNullOrWhiteSpace(model.ReraNumber) ? null : model.ReraNumber.Trim();
        model.Message = string.IsNullOrWhiteSpace(model.Message) ? null : model.Message.Trim();
        model.Status = "Pending";
        model.CreatedAt = DateTime.UtcNow;

        _db.AgentRegistrations.Add(model);
        await _db.SaveChangesAsync();
        if (Request.Headers.XRequestedWith == "XMLHttpRequest")
            return Ok(new { success = true, message = "Registration submitted successfully. Our team will contact you shortly." });
        TempData["AgentRegistrationSuccess"] = "Registration submitted successfully. Our team will contact you shortly.";
        return RedirectToAction(nameof(AgentRegistration));
    }

    [HttpGet("/post-free-property-ad")]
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

        var maxImages = Math.Clamp(_configuration.GetValue<int>("Database:MaxImagesPerProperty"), 1, 10);
        var maxImageBytes = _configuration.GetValue<long>("Database:MaxImageBytes");
        var allowedImageTypes = _configuration.GetSection("Database:AllowedImageContentTypes").Get<string[]>()
            ?.ToHashSet(StringComparer.OrdinalIgnoreCase) ?? [];
        var files = Request.Form.Files.Take(maxImages).ToList();
        try
        {
            foreach (var file in files)
                ImageUploadReader.Validate(file, maxImageBytes, allowedImageTypes);
        }
        catch (InvalidDataException ex)
        {
            return BadRequest(new { errors = new[] { ex.Message } });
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
                PriceAmount = PriceParser.Parse(model.Price),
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

            var images = new List<PostAdImage>();
            short idx = 0;
            foreach (var file in files)
            {
                images.Add(new PostAdImage
                {
                    PostAdSubmissionId = submission.Id,
                    ImageIndex = idx++,
                    FileName = Path.GetFileName(file.FileName),
                    ContentType = file.ContentType,
                    Data = await ImageUploadReader.ReadAsync(file, HttpContext.RequestAborted)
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

    [HttpGet("/properties/{id:guid}")]
    public async Task<IActionResult> PropertyDetail(Guid id)
    {
        var property = await _db.PostAdSubmissions.AsNoTracking()
            .Include(x => x.AssignedAgent)
            .FirstOrDefaultAsync(x => x.Id == id && x.Status == "Approved");
        if (property is null) return NotFound();

        await _db.PostAdSubmissions.Where(x => x.Id == id)
            .ExecuteUpdateAsync(update => update.SetProperty(x => x.ViewCount, x => x.ViewCount + 1));
        property.ViewCount++;
        ViewBag.YouTubeEmbedUrl = GetYouTubeEmbedUrl(property.YoutubeUrl);
        return View(property);
    }

    private static string? GetYouTubeEmbedUrl(string? value)
    {
        if (string.IsNullOrWhiteSpace(value) ||
            !Uri.TryCreate(value.Trim(), UriKind.Absolute, out var uri))
            return null;

        var host = uri.Host.ToLowerInvariant().Replace("www.", string.Empty);
        string? videoId = null;
        if (host == "youtu.be")
            videoId = uri.AbsolutePath.Trim('/').Split('/')[0];
        else if (host is "youtube.com" or "m.youtube.com")
        {
            if (uri.AbsolutePath.Equals("/watch", StringComparison.OrdinalIgnoreCase))
                videoId = Microsoft.AspNetCore.WebUtilities.QueryHelpers.ParseQuery(uri.Query)["v"].FirstOrDefault();
            else if (uri.AbsolutePath.StartsWith("/embed/", StringComparison.OrdinalIgnoreCase) ||
                     uri.AbsolutePath.StartsWith("/shorts/", StringComparison.OrdinalIgnoreCase))
                videoId = uri.AbsolutePath.Split('/', StringSplitOptions.RemoveEmptyEntries).ElementAtOrDefault(1);
        }

        return !string.IsNullOrWhiteSpace(videoId) && Regex.IsMatch(videoId, "^[A-Za-z0-9_-]{6,20}$")
            ? $"https://www.youtube.com/embed/{videoId}"
            : null;
    }

    [HttpGet]
    public async Task<IActionResult> PropertyImage(Guid propertyId, short index = 0)
    {
        var entityTag = $"\"property-{propertyId:N}-{index}\"";
        Response.Headers.ETag = entityTag;
        Response.Headers.CacheControl = "public,max-age=604800,immutable";
        if (Request.Headers.IfNoneMatch.Any(value => value?.Contains(entityTag, StringComparison.Ordinal) == true))
            return StatusCode(StatusCodes.Status304NotModified);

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

    [HttpGet("/404")]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult NotFoundPage()
    {
        Response.StatusCode = StatusCodes.Status404NotFound;
        ViewData["Title"] = "Page Not Found";
        ViewData["MetaDescription"] = "The page you requested could not be found. Search STM Promoters property listings or return to the homepage.";
        ViewData["Robots"] = "noindex, follow";
        return View("NotFound");
    }

    [HttpGet("/500")]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult ServerError()
    {
        Response.StatusCode = StatusCodes.Status500InternalServerError;
        ViewData["Title"] = "Server Error";
        ViewData["MetaDescription"] = "STM Promoters could not process this request right now. Please try again or contact the team.";
        ViewData["Robots"] = "noindex, nofollow";
        return View("ServerError", new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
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
        var price = x.PriceAmount ?? PriceParser.Parse(x.Price);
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
            x.AssignedAgent?.Name ?? "STM Promoters",
            x.AssignedAgent?.Phone ?? "+91 94428 68876",
            x.ImagesCount > 0 ? Url.Action(nameof(PropertyImage), new { propertyId = x.Id, index = 0 }) : null,
            Url.Action(nameof(PropertyDetail), new { id = x.Id }),
            createdAt,
            createdAt);
    }

    private static Expression<Func<PostAdSubmission, bool>> BuildLocationPredicate(IEnumerable<string> locations)
    {
        var property = Expression.Parameter(typeof(PostAdSubmission), "property");
        var locationProperty = Expression.Property(property, nameof(PostAdSubmission.Location));
        var toLower = typeof(string).GetMethod(nameof(string.ToLower), Type.EmptyTypes)!;
        var contains = typeof(string).GetMethod(nameof(string.Contains), [typeof(string)])!;
        var loweredLocation = Expression.Call(locationProperty, toLower);

        Expression? body = null;
        foreach (var location in locations.Select(x => x.Trim().ToLowerInvariant()).Where(x => x.Length > 0))
        {
            var containsTerm = Expression.Call(loweredLocation, contains, Expression.Constant(location));
            body = body is null ? containsTerm : Expression.OrElse(body, containsTerm);
        }

        return Expression.Lambda<Func<PostAdSubmission, bool>>(body ?? Expression.Constant(true), property);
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

    private string GetSiteUrl()
    {
        var configuredSiteUrl = _configuration["Seo:SiteUrl"]?.Trim().TrimEnd('/');
        if (!string.IsNullOrWhiteSpace(configuredSiteUrl))
            return configuredSiteUrl;

        return $"{Request.Scheme}://{Request.Host}".TrimEnd('/');
    }

    private sealed record SemanticSearchResponse(
        [property: JsonPropertyName("query")] string Query,
        [property: JsonPropertyName("count")] int Count,
        [property: JsonPropertyName("results")] IReadOnlyList<SemanticSearchResult> Results);

    private sealed record SemanticSearchResult(
        [property: JsonPropertyName("property_id")] string PropertyId,
        [property: JsonPropertyName("score")] double Score);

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
