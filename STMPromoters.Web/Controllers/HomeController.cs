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
using STMPromoters.Web.Services;

namespace STMPromoters.Web.Controllers;

public class HomeController : Controller
{
    private const string ContactProtectedReply = "Contact details are protected for privacy. Please click the Contact Owner or Schedule Site Visit button. Our team will assist you.";
    private const string PropertyOnlyReply = "I can help only with property-related enquiries. Please ask about property location, price, type, amenities, approval, or site visit.";

    private static readonly string[] PropertyIntentTerms =
    [
        "property", "properties", "plot", "plots", "land", "site", "villa", "house", "home", "flat", "apartment",
        "commercial", "office", "shop", "warehouse", "farm", "agricultural", "real estate", "buy", "sell", "rent",
        "lease", "price", "cost", "budget", "rate", "lakh", "lakhs", "crore", "location", "area", "sqft", "cent",
        "cents", "acre", "bhk", "bedroom", "bathroom", "facing", "dtcp", "cmda", "approval", "approved", "amenity",
        "amenities", "school", "schools", "hospital", "hospitals", "college", "colleges", "it park", "nearby",
        "compare", "comparison", "visit", "schedule", "book", "growth", "appreciation", "future", "investment",
        "scope", "roi", "returns", "demand", "development", "develop", "trend", "after 2 years", "saravanampatti", "keeranatham", "ganapathy",
        "peelamedu", "singanallur", "sulur", "coimbatore"
    ];

    private static readonly string[] GreetingTerms =
    [
        "hi", "hello", "hey", "vanakkam", "good morning", "good afternoon", "good evening"
    ];

    private static readonly string[] ContactInfoTerms =
    [
        "phone", "mobile", "number", "contact", "call", "whatsapp", "email", "mail", "owner contact",
        "owner phone", "owner number", "agent contact", "agent phone", "agent number", "broker contact",
        "personal details", "aadhaar", "aadhar", "pan", "id proof", "bank", "payment", "upi", "account number",
        "ifsc", "address proof"
    ];

    private static readonly string[] BlockedTopicTerms =
    [
        "politics", "political", "religion", "religious", "adult", "medical", "doctor", "medicine", "legal",
        "lawyer", "court", "chatgpt", "joke", "recipe", "movie", "cricket", "weather", "news", "coding",
        "programming", "homework"
    ];

    private static readonly Dictionary<string, string[]> ChatLocationAliases = new(StringComparer.OrdinalIgnoreCase)
    {
        ["saravanampatti"] = ["saravanampatty", "saravanpatty", "saravanpatti", "saravanmpatti", "saeavanampatti", "saravanam patti"],
        ["gandhipuram"] = ["gandipuram", "gandipurm", "gandhi puram"],
        ["keeranatham"] = ["keeranathm", "keeranatham it park", "keeranatham layout"],
        ["peelamedu"] = ["peelamadu", "peelamedu"],
        ["singanallur"] = ["singanallor", "singanallur"],
        ["vadavalli"] = ["vadavali", "vadavalli"],
        ["thudiyalur"] = ["thudialur", "thudiyalur"]
    };

    private readonly IConfiguration _configuration;
    private readonly AppDbContext _db;
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly ILogger<HomeController> _logger;
    private readonly UserAuthService _userAuthService;

    public HomeController(
        IConfiguration configuration,
        AppDbContext db,
        IHttpClientFactory httpClientFactory,
        ILogger<HomeController> logger,
        UserAuthService userAuthService)
    {
        _configuration = configuration;
        _db = db;
        _httpClientFactory = httpClientFactory;
        _logger = logger;
        _userAuthService = userAuthService;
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
        await EnsurePropertySubmissionSchemaAsync();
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
        await EnsurePropertySubmissionSchemaAsync();
        var query = _db.PostAdSubmissions.AsNoTracking()
            .Include(x => x.AssignedAgent)
            .Include(x => x.AgentAssignments)
                .ThenInclude(x => x.AgentRegistration)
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
        limit = Math.Clamp(limit, 1, 100);
        var total = await query.CountAsync();
        var records = await query.Skip((page - 1) * limit).Take(limit).ToListAsync();
        var properties = records.Select(ToPropertyDto).ToList();
        return Json(new { properties, total, page, limit });
    }

    [HttpGet("/api/properties/{id:guid}")]
    public async Task<IActionResult> ApprovedProperty(Guid id)
    {
        await EnsurePropertySubmissionSchemaAsync();
        var property = await _db.PostAdSubmissions.AsNoTracking()
            .Include(x => x.AssignedAgent)
            .Include(x => x.AgentAssignments)
                .ThenInclude(x => x.AgentRegistration)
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
        await EnsurePropertySubmissionSchemaAsync();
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

    [HttpGet("/signin")]
    public IActionResult SignIn()
    {
        ViewData["Title"] = "Sign In";
        ViewData["MetaDescription"] = "Sign in to STM Promoters to save properties, view recently viewed listings, submit enquiries, and schedule site visits.";
        ViewData["CanonicalPath"] = "/signin";
        return View();
    }

    [HttpGet("/signup")]
    public IActionResult SignUp()
    {
        ViewData["Title"] = "Sign Up";
        ViewData["MetaDescription"] = "Create an STM Promoters account to save properties, compare listings, submit enquiries, and schedule site visits.";
        ViewData["CanonicalPath"] = "/signup";
        return View();
    }

    [HttpGet("/profile")]
    public IActionResult Profile()
    {
        ViewData["Title"] = "My Profile";
        ViewData["MetaDescription"] = "Manage your STM Promoters profile, watchlist, enquiries, and account actions.";
        ViewData["CanonicalPath"] = "/profile";
        ViewData["Robots"] = "noindex, nofollow";
        return View();
    }

    [HttpGet("/agent-registration")]
    public IActionResult AgentRegistration()
    {
        ViewBag.PostAdFormOptions = GetPostAdFormOptions();
        return View(new AgentRegistration());
    }

    [HttpPost("/agent-registration")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AgentRegistration(AgentRegistration model)
    {
        var currentUser = await _userAuthService.GetCurrentUserAsync(HttpContext);
        if (currentUser is null)
        {
            if (Request.Headers.XRequestedWith == "XMLHttpRequest")
                return Unauthorized(new { error = "Please sign in to register as an agent." });
            return RedirectToAction(nameof(SignIn), new { returnUrl = Url.Action(nameof(AgentRegistration)) });
        }

        await EnsureAgentRegistrationSchemaAsync();

        model.UserId = currentUser.Id;
        if (string.IsNullOrWhiteSpace(model.Name)) model.Name = currentUser.Name;
        if (string.IsNullOrWhiteSpace(model.Email)) model.Email = currentUser.Email;
        if (string.IsNullOrWhiteSpace(model.Phone) && !string.IsNullOrWhiteSpace(currentUser.MobileNumber)) model.Phone = currentUser.MobileNumber;

        if (!ModelState.IsValid)
        {
            if (Request.Headers.XRequestedWith == "XMLHttpRequest")
                return BadRequest(new { errors = ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage) });
            ViewBag.PostAdFormOptions = GetPostAdFormOptions();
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

        try
        {
            _db.AgentRegistrations.Add(model);
            await EnsureUserRoleAsync(currentUser.Id, "AgentPending");
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateException ex)
        {
            if (Request.Headers.XRequestedWith == "XMLHttpRequest")
                return StatusCode(StatusCodes.Status500InternalServerError, new { error = $"Unable to submit registration. Database error: {GetRootMessage(ex)}" });
            ModelState.AddModelError(string.Empty, "Unable to submit registration. Please try again.");
            ViewBag.PostAdFormOptions = GetPostAdFormOptions();
            return View(model);
        }
        catch (Exception ex)
        {
            if (Request.Headers.XRequestedWith == "XMLHttpRequest")
                return StatusCode(StatusCodes.Status500InternalServerError, new { error = $"Unable to submit registration. Server error: {GetRootMessage(ex)}" });
            ModelState.AddModelError(string.Empty, "Unable to submit registration. Please try again.");
            ViewBag.PostAdFormOptions = GetPostAdFormOptions();
            return View(model);
        }

        if (Request.Headers.XRequestedWith == "XMLHttpRequest")
            return Ok(new { success = true, message = "Registration submitted successfully. Our team will contact you shortly." });
        TempData["AgentRegistrationSuccess"] = "Registration submitted successfully. Our team will contact you shortly.";
        return RedirectToAction(nameof(AgentRegistration));
    }

    [HttpGet("/post-free-property-ad")]
    public IActionResult PostAd()
    {
        ViewBag.PostAdFormOptions = GetPostAdFormOptions();

        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SubmitPostAd([FromForm] PostAdSubmissionViewModel model)
    {
        var currentUser = await _userAuthService.GetCurrentUserAsync(HttpContext);
        if (currentUser is null)
        {
            return Unauthorized(new { errors = new[] { "Please sign in to post a property ad." } });
        }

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
                UserId = currentUser.Id,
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
            await EnsureUserRoleAsync(currentUser.Id, IsOwnerLike(model.OwnerType) ? "Owner" : "Seller");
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
        await EnsurePropertySubmissionSchemaAsync();
        var property = await _db.PostAdSubmissions.AsNoTracking()
            .Include(x => x.AssignedAgent)
            .Include(x => x.AgentAssignments)
                .ThenInclude(x => x.AgentRegistration)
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

    [HttpPost("/api/chat")]
    public async Task<IActionResult> Chat([FromBody] ChatRequest request)
    {
        var message = request.Message?.Trim() ?? string.Empty;
        var chatAction = GetChatAction(message);
        if (chatAction != ChatAction.None)
            return await HandleChatActionAsync(chatAction, message);

        var safety = CheckChatSafety(message);

        if (safety == ChatSafetyResult.ContactOrPersonalInfo)
            return Ok(new ChatResponse(ContactProtectedReply, [], null));

        if (safety == ChatSafetyResult.BlockedOrUnrelated)
            return Ok(new ChatResponse(PropertyOnlyReply, [], null));

        if (safety == ChatSafetyResult.Greeting)
        {
            return Ok(new ChatResponse(
                "Hello. I can help you search STM Promoters properties by location, price, type, BHK, facing, approval, amenities, nearby facilities, comparison, or site visit.",
                [],
                Url.Action(nameof(PropertyList))));
        }

        var properties = await _db.PostAdSubmissions.AsNoTracking()
            .Where(x => x.Status == "Approved")
            .OrderByDescending(x => x.ApprovedAt ?? x.CreatedAt)
            .Take(150)
            .ToListAsync();

        if (IsGrowthOutlookQuery(message))
        {
            var outlookMatches = RankChatProperties(properties, message)
                .Take(5)
                .Select(x => ToChatPropertyDto(x.Property))
                .ToList();

            return Ok(new ChatResponse(BuildGrowthOutlookReply(message, properties), outlookMatches, BuildPropertyListUrl(message)));
        }

        var matches = RankChatProperties(properties, message)
            .Take(5)
            .Select(x => ToChatPropertyDto(x.Property))
            .ToList();

        if (matches.Count == 0)
        {
            return Ok(new ChatResponse(
                "I could not find an exact match in the current approved listings. You can ask by location, budget, property type, BHK, facing, approval, or nearby facilities.",
                [],
                BuildPropertyListUrl(message)));
        }

        var reply = matches.Count == 1
            ? "I found 1 matching property. Please use View Details, Contact Owner, or Schedule Site Visit for the next step."
            : $"I found {matches.Count} matching properties. Please use View Details, Contact Owner, or Schedule Site Visit for the next step.";

        return Ok(new ChatResponse(reply, matches, BuildPropertyListUrl(message)));
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }

    private ChatSafetyResult CheckChatSafety(string message)
    {
        if (string.IsNullOrWhiteSpace(message))
            return ChatSafetyResult.BlockedOrUnrelated;

        var normalized = NormalizeChatText(message);

        if (Regex.IsMatch(message, @"[A-Z0-9._%+-]+@[A-Z0-9.-]+\.[A-Z]{2,}", RegexOptions.IgnoreCase)
            || Regex.IsMatch(message, @"(?:\+?\d[\d\-\s]{7,}\d)")
            || ContainsAnyTerm(normalized, ContactInfoTerms))
            return ChatSafetyResult.ContactOrPersonalInfo;

        if (ContainsAnyTerm(normalized, BlockedTopicTerms))
            return ChatSafetyResult.BlockedOrUnrelated;

        if (GreetingTerms.Any(term => normalized == term || normalized.StartsWith(term + " ", StringComparison.Ordinal)))
            return ChatSafetyResult.Greeting;

        return ContainsAnyTerm(normalized, PropertyIntentTerms)
            ? ChatSafetyResult.Property
            : ChatSafetyResult.BlockedOrUnrelated;
    }

    private async Task<IActionResult> HandleChatActionAsync(ChatAction action, string message)
    {
        var user = await _userAuthService.GetCurrentUserAsync(HttpContext);
        if (user is null)
        {
            return Ok(new ChatResponse(
                "Please login or signup to save properties, compare listings, contact owner, or schedule a site visit.",
                [],
                BuildPropertyListUrl(message)));
        }

        var properties = await _db.PostAdSubmissions.AsNoTracking()
            .Where(x => x.Status == "Approved")
            .OrderByDescending(x => x.ApprovedAt ?? x.CreatedAt)
            .Take(150)
            .ToListAsync();

        var matches = RankChatProperties(properties, message).Take(5).Select(x => x.Property).ToList();
        if (matches.Count == 0)
        {
            return Ok(new ChatResponse(
                "Please choose a property first. You can search by location, price, type, BHK, facing, or approval, then use Save Property, Compare, Contact Owner, or Schedule Site Visit.",
                [],
                BuildPropertyListUrl(message)));
        }

        var first = matches[0];
        var reply = action switch
        {
            ChatAction.Save => await SaveFromChatAsync(user.Id, first.Id),
            ChatAction.Contact => await EnquiryFromChatAsync(user.Id, first.Id, "User requested owner contact from chatbot."),
            ChatAction.ScheduleVisit => await SiteVisitFromChatAsync(user.Id, first.Id, "User requested site visit from chatbot."),
            ChatAction.Compare => await CompareFromChatAsync(user.Id, matches.Select(x => x.Id).Take(5).ToArray()),
            _ => "Please use the protected property action buttons."
        };

        return Ok(new ChatResponse(reply, matches.Take(5).Select(ToChatPropertyDto).ToList(), BuildPropertyListUrl(message)));
    }

    private async Task<string> SaveFromChatAsync(Guid userId, Guid propertyId)
    {
        if (!await _db.UserWatchlist.AnyAsync(x => x.UserId == userId && x.PropertyId == propertyId))
            _db.UserWatchlist.Add(new UserWatchlistItem { UserId = userId, PropertyId = propertyId });
        await _db.SaveChangesAsync();
        return "Saved this property to your watchlist.";
    }

    private async Task<string> EnquiryFromChatAsync(Guid userId, Guid propertyId, string message)
    {
        _db.PropertyEnquiries.Add(new PropertyEnquiry { UserId = userId, PropertyId = propertyId, Message = message });
        _db.SecurityAuditLogs.Add(new SecurityAuditLog { UserId = userId, EventType = "chat_contact_owner", Details = propertyId.ToString(), IpAddress = HttpContext.Connection.RemoteIpAddress?.ToString() });
        await _db.SaveChangesAsync();
        return "Contact request submitted securely. Contact details are protected for privacy, and our team will assist you.";
    }

    private async Task<string> SiteVisitFromChatAsync(Guid userId, Guid propertyId, string message)
    {
        _db.SiteVisitRequests.Add(new SiteVisitRequest { UserId = userId, PropertyId = propertyId, Message = message });
        _db.SecurityAuditLogs.Add(new SecurityAuditLog { UserId = userId, EventType = "chat_site_visit", Details = propertyId.ToString(), IpAddress = HttpContext.Connection.RemoteIpAddress?.ToString() });
        await _db.SaveChangesAsync();
        return "Site visit request submitted securely. Our team will follow up through the protected workflow.";
    }

    private async Task<string> CompareFromChatAsync(Guid userId, Guid[] propertyIds)
    {
        if (propertyIds.Length < 2)
            return "I found only one matching property. Search a broader area or type to compare multiple properties.";
        _db.PropertyComparisons.Add(new PropertyComparison { UserId = userId, PropertyIdsCsv = string.Join(',', propertyIds) });
        await _db.SaveChangesAsync();
        return "Comparison saved for the matching properties.";
    }

    private static ChatAction GetChatAction(string message)
    {
        var normalized = NormalizeChatText(message);
        if (ContainsAnyTerm(normalized, ["save", "watchlist", "shortlist", "favorite", "favourite"]))
            return ChatAction.Save;
        if (ContainsAnyTerm(normalized, ["compare", "comparison"]))
            return ChatAction.Compare;
        if (ContainsAnyTerm(normalized, ["schedule visit", "site visit", "book visit", "visit request"]))
            return ChatAction.ScheduleVisit;
        if (ContainsAnyTerm(normalized, ["contact owner", "contact agent", "owner contact", "agent contact"]))
            return ChatAction.Contact;
        return ChatAction.None;
    }

    private static IEnumerable<(PostAdSubmission Property, int Score)> RankChatProperties(IEnumerable<PostAdSubmission> properties, string message)
    {
        var normalized = NormalizeChatText(message);
        var requestedType = GetRequestedChatPropertyType(normalized);
        normalized = ApplyChatLocationAliases(normalized);
        var terms = normalized.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Where(term => term.Length >= 3)
            .Distinct()
            .ToArray();

        foreach (var property in properties)
        {
            if (!MatchesRequestedChatPropertyType(property, requestedType))
                continue;

            var searchable = NormalizeChatText(string.Join(' ',
                property.Title,
                property.Location,
                property.PropertyType,
                property.AdType,
                property.Price,
                property.Bedrooms,
                property.Bathrooms,
                property.Facing,
                property.Approval,
                property.Amenities,
                property.Description));

            var score = 0;
            foreach (var term in terms)
            {
                if (searchable.Contains(term, StringComparison.Ordinal))
                    score += 2;
                else if (HasFuzzyTokenMatch(term, searchable))
                    score += 1;
            }

            if (!string.IsNullOrWhiteSpace(property.Location) && IsFuzzyPhraseMatch(normalized, NormalizeChatText(property.Location)))
                score += 8;

            if (!string.IsNullOrWhiteSpace(property.PropertyType) && normalized.Contains(NormalizeChatText(property.PropertyType), StringComparison.Ordinal))
                score += 5;

            if (!string.IsNullOrWhiteSpace(property.Approval) && normalized.Contains(NormalizeChatText(property.Approval), StringComparison.Ordinal))
                score += 4;

            if (!string.IsNullOrWhiteSpace(property.Facing) && normalized.Contains(NormalizeChatText(property.Facing), StringComparison.Ordinal))
                score += 3;

            if (score > 0)
                yield return (property, score);
        }
    }

    private static ChatRequestedPropertyType GetRequestedChatPropertyType(string normalizedMessage)
    {
        if (ContainsAnyTerm(normalizedMessage, ["plot", "plots", "land", "site", "residential land", "residential plot"]))
            return ChatRequestedPropertyType.Plot;

        if (ContainsAnyTerm(normalizedMessage, ["villa", "villas"]))
            return ChatRequestedPropertyType.Villa;

        if (ContainsAnyTerm(normalizedMessage, ["house", "houses", "home", "independent house"]))
            return ChatRequestedPropertyType.House;

        if (ContainsAnyTerm(normalizedMessage, ["apartment", "apartments", "flat", "flats"]))
            return ChatRequestedPropertyType.Apartment;

        if (ContainsAnyTerm(normalizedMessage, ["commercial", "office", "shop", "showroom", "warehouse", "godown"]))
            return ChatRequestedPropertyType.Commercial;

        return ChatRequestedPropertyType.Any;
    }

    private static bool MatchesRequestedChatPropertyType(PostAdSubmission property, ChatRequestedPropertyType requestedType)
    {
        if (requestedType == ChatRequestedPropertyType.Any)
            return true;

        var type = NormalizeChatText(property.PropertyType);
        var title = NormalizeChatText(property.Title);
        var combined = $"{type} {title}";

        return requestedType switch
        {
            ChatRequestedPropertyType.Plot => ContainsAnyTerm(combined, ["plot", "land", "site"]),
            ChatRequestedPropertyType.Villa => combined.Contains("villa", StringComparison.Ordinal),
            ChatRequestedPropertyType.House => ContainsAnyTerm(combined, ["house", "home"]),
            ChatRequestedPropertyType.Apartment => ContainsAnyTerm(combined, ["apartment", "flat"]),
            ChatRequestedPropertyType.Commercial => ContainsAnyTerm(combined, ["commercial", "office", "shop", "showroom", "warehouse", "godown"]),
            _ => true
        };
    }

    private static string ApplyChatLocationAliases(string normalizedText)
    {
        var result = normalizedText;
        foreach (var (canonical, aliases) in ChatLocationAliases)
        {
            var canonicalNormalized = NormalizeChatText(canonical);
            foreach (var alias in aliases.Select(NormalizeChatText))
            {
                result = Regex.Replace(result, $@"\b{Regex.Escape(alias)}\b", canonicalNormalized, RegexOptions.IgnoreCase);
            }
        }

        return result;
    }

    private static bool HasFuzzyTokenMatch(string queryTerm, string searchableText)
    {
        if (queryTerm.Length < 5)
            return false;

        return searchableText
            .Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Any(token => IsSimilarToken(queryTerm, token));
    }

    private static bool IsFuzzyPhraseMatch(string normalizedQuery, string normalizedTarget)
    {
        if (string.IsNullOrWhiteSpace(normalizedTarget))
            return false;

        if (normalizedQuery.Contains(normalizedTarget, StringComparison.Ordinal))
            return true;

        var targetTokens = normalizedTarget.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        return targetTokens.Length > 0 && targetTokens.All(target => normalizedQuery
            .Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Any(query => IsSimilarToken(query, target)));
    }

    private static bool IsSimilarToken(string queryTerm, string targetTerm)
    {
        if (queryTerm.Equals(targetTerm, StringComparison.Ordinal))
            return true;

        if (queryTerm.Length < 5 || targetTerm.Length < 5)
            return false;

        var distance = LevenshteinDistance(queryTerm, targetTerm);
        var maxLength = Math.Max(queryTerm.Length, targetTerm.Length);
        var allowedDistance = maxLength <= 7 ? 1 : 2;

        return distance <= allowedDistance || 1 - (distance / (double)maxLength) >= 0.78;
    }

    private static int LevenshteinDistance(string source, string target)
    {
        if (source.Length == 0) return target.Length;
        if (target.Length == 0) return source.Length;

        var previous = new int[target.Length + 1];
        var current = new int[target.Length + 1];

        for (var j = 0; j <= target.Length; j++)
            previous[j] = j;

        for (var i = 1; i <= source.Length; i++)
        {
            current[0] = i;
            for (var j = 1; j <= target.Length; j++)
            {
                var cost = source[i - 1] == target[j - 1] ? 0 : 1;
                current[j] = Math.Min(
                    Math.Min(current[j - 1] + 1, previous[j] + 1),
                    previous[j - 1] + cost);
            }

            (previous, current) = (current, previous);
        }

        return previous[target.Length];
    }

    private ChatPropertyDto ToChatPropertyDto(PostAdSubmission property)
    {
        var area = property.BuiltupArea ?? property.LandArea;
        var areaUnit = property.BuiltupArea.HasValue ? property.BuiltupAreaUnit : property.LandAreaUnit;
        var detailUrl = Url.Action(nameof(PropertyDetail), new { id = property.Id }) ?? $"/properties/{property.Id}";
        var contactActionUrl = $"{detailUrl}#contact-form";
        return new ChatPropertyDto(
            property.Id,
            property.Title,
            property.Location,
            property.Price,
            area.HasValue ? $"{area:0.##} {areaUnit}".Trim() : string.Empty,
            property.PropertyType,
            property.Facing,
            property.Approval,
            ParseFirstNumber(property.Bedrooms),
            property.Bathrooms,
            TruncateForChat(property.Description, 130),
            detailUrl,
            contactActionUrl,
            contactActionUrl);
    }

    private string BuildPropertyListUrl(string message)
    {
        var correctedMessage = string.IsNullOrWhiteSpace(message)
            ? string.Empty
            : ApplyChatLocationAliases(NormalizeChatText(message));
        var query = string.IsNullOrWhiteSpace(correctedMessage)
            ? null
            : new { aiQuery = correctedMessage };

        return Url.Action(nameof(PropertyList), query) ?? "/properties";
    }

    private static bool IsGrowthOutlookQuery(string message)
    {
        var normalized = NormalizeChatText(message);
        var growthTerms = new[]
        {
            "growth", "appreciation", "future", "investment", "scope", "roi", "return", "returns",
            "demand", "development", "develop", "trend", "after 2 years", "next 2 years", "after two years"
        };

        return ContainsAnyTerm(normalized, growthTerms);
    }

    private static string BuildGrowthOutlookReply(string message, IReadOnlyList<PostAdSubmission> properties)
    {
        var normalized = NormalizeChatText(message);
        var location = FindMentionedLocation(normalized, properties);
        var locationProperties = string.IsNullOrWhiteSpace(location)
            ? properties
            : properties.Where(x => NormalizeChatText(x.Location).Contains(NormalizeChatText(location), StringComparison.Ordinal)).ToList();

        var propertyCount = locationProperties.Count;
        var approvedCount = locationProperties.Count(x => (x.Approval ?? string.Empty).Contains("DTCP", StringComparison.OrdinalIgnoreCase)
            || (x.Approval ?? string.Empty).Contains("CMDA", StringComparison.OrdinalIgnoreCase));
        var nearSchools = locationProperties.Count(x => ContainsAnyTerm(NormalizeChatText($"{x.Amenities} {x.Description}"), ["school", "schools", "college", "colleges"]));
        var nearItParks = locationProperties.Count(x => ContainsAnyTerm(NormalizeChatText($"{x.Amenities} {x.Description} {x.Location}"), ["it park", "tech park", "keeranatham", "saravanampatti"]));
        var recentCount = locationProperties.Count(x => (x.ApprovedAt ?? x.CreatedAt) >= DateTime.UtcNow.AddDays(-120));
        var displayLocation = string.IsNullOrWhiteSpace(location) ? "this area" : ToTitleCase(location);

        var signals = new List<string>();
        if (propertyCount > 0) signals.Add($"{propertyCount} approved listing signal{(propertyCount == 1 ? "" : "s")} in/near {displayLocation}");
        if (approvedCount > 0) signals.Add($"{approvedCount} approved property option{(approvedCount == 1 ? "" : "s")}");
        if (nearItParks > 0) signals.Add("nearby IT/employment demand");
        if (nearSchools > 0) signals.Add("school/college convenience");
        if (recentCount > 0) signals.Add("recent listing activity");

        var signalText = signals.Count > 0
            ? string.Join(", ", signals)
            : "location, road access, approval status, nearby employment, and available amenities";

        return $"For {displayLocation}, the next 2 years look positive if infrastructure and buyer demand continue improving. Based on current listing signals, I would check: {signalText}. This is a real-estate outlook, not a guaranteed price prediction. For a safer decision, compare approved plots/properties, road access, nearby schools or IT parks, and schedule a site visit before finalizing.";
    }

    private static string? FindMentionedLocation(string normalizedMessage, IEnumerable<PostAdSubmission> properties)
    {
        var knownLocations = properties
            .SelectMany(x => (x.Location ?? string.Empty).Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            .Select(NormalizeChatText)
            .Where(x => x.Length >= 4)
            .Distinct()
            .OrderByDescending(x => x.Length)
            .ToList();

        var commonLocations = new[]
        {
            "saravanampatti", "keeranatham", "ganapathy", "peelamedu", "singanallur", "sulur",
            "rs puram", "gandhipuram", "vadavalli", "thudiyalur", "coimbatore"
        };

        foreach (var location in commonLocations.Concat(knownLocations).Distinct())
        {
            if (normalizedMessage.Contains(location, StringComparison.Ordinal))
                return location;
        }

        return null;
    }

    private static string ToTitleCase(string value) =>
        string.Join(' ', value.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(word => char.ToUpperInvariant(word[0]) + word[1..]));

    private static string NormalizeChatText(string value) =>
        Regex.Replace(value.ToLowerInvariant(), @"[^\p{L}\p{N}\s]+", " ").Trim();

    private static bool ContainsAnyTerm(string normalizedText, IEnumerable<string> terms) =>
        terms.Any(term => normalizedText.Contains(NormalizeChatText(term), StringComparison.Ordinal));

    private static string TruncateForChat(string value, int maxLength)
    {
        if (string.IsNullOrWhiteSpace(value) || value.Length <= maxLength)
            return value;

        return value[..maxLength].TrimEnd() + "...";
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

    private async Task EnsureUserRoleAsync(Guid userId, string roleName)
    {
        if (!await _db.UserRoles.AnyAsync(x => x.UserId == userId && x.RoleName == roleName))
        {
            _db.UserRoles.Add(new UserRole { UserId = userId, RoleName = roleName });
        }
    }

    private async Task EnsureAgentRegistrationSchemaAsync()
    {
        await _db.Database.ExecuteSqlRawAsync(@"
            CREATE TABLE IF NOT EXISTS agentregistrations (
                id uuid PRIMARY KEY,
                userid uuid,
                name varchar(150) NOT NULL,
                phone varchar(30) NOT NULL,
                email varchar(250) NOT NULL,
                agenttype varchar(50) NOT NULL,
                propertyspecialization varchar(100) NOT NULL DEFAULT 'General Real Estate',
                agencyname varchar(150),
                experienceyears integer,
                servicearea varchar(250) NOT NULL,
                reranumber varchar(100),
                message varchar(1000),
                consent boolean NOT NULL,
                status varchar(30) NOT NULL DEFAULT 'Pending',
                createdat timestamptz NOT NULL DEFAULT now()
            );
            ALTER TABLE agentregistrations ADD COLUMN IF NOT EXISTS userid uuid;
            ALTER TABLE agentregistrations ADD COLUMN IF NOT EXISTS propertyspecialization varchar(100) NOT NULL DEFAULT 'General Real Estate';
            CREATE INDEX IF NOT EXISTS ix_agentregistrations_userid ON agentregistrations (userid);
            CREATE INDEX IF NOT EXISTS ix_agentregistrations_status_createdat ON agentregistrations (status, createdat DESC);
        ");
    }

    private static string GetRootMessage(Exception ex)
    {
        while (ex.InnerException is not null) ex = ex.InnerException;
        return ex.Message;
    }

    private PostAdFormOptions GetPostAdFormOptions() =>
        _configuration.GetSection("PostAdForm").Get<PostAdFormOptions>() ?? new PostAdFormOptions();

    private async Task EnsurePropertySubmissionSchemaAsync()
    {
        await _db.Database.ExecuteSqlRawAsync(@"
            ALTER TABLE postadsubmissions ADD COLUMN IF NOT EXISTS userid uuid;
            ALTER TABLE postadsubmissions ADD COLUMN IF NOT EXISTS viewcount integer NOT NULL DEFAULT 0;
            ALTER TABLE postadsubmissions ADD COLUMN IF NOT EXISTS approvedat timestamptz;
            ALTER TABLE postadsubmissions ADD COLUMN IF NOT EXISTS soldat timestamptz;
            ALTER TABLE postadsubmissions ADD COLUMN IF NOT EXISTS priceamount numeric(18,2);
            ALTER TABLE postadsubmissions ADD COLUMN IF NOT EXISTS assignedagentid uuid;
            ALTER TABLE postadsubmissions ADD COLUMN IF NOT EXISTS reviewcomment varchar(1000);
            ALTER TABLE postadsubmissions ADD COLUMN IF NOT EXISTS imagescount integer NOT NULL DEFAULT 0;
            CREATE INDEX IF NOT EXISTS ix_postadsubmissions_userid ON postadsubmissions (userid);
            CREATE INDEX IF NOT EXISTS ix_postadsubmissions_status_createdat ON postadsubmissions (status, createdat DESC);
            CREATE INDEX IF NOT EXISTS ix_postadsubmissions_status_approvedat ON postadsubmissions (status, approvedat DESC);
            CREATE INDEX IF NOT EXISTS ix_postadsubmissions_assignedagentid ON postadsubmissions (assignedagentid);

            ALTER TABLE agentregistrations ADD COLUMN IF NOT EXISTS userid uuid;
            ALTER TABLE agentregistrations ADD COLUMN IF NOT EXISTS propertyspecialization varchar(100) NOT NULL DEFAULT 'General Real Estate';
            CREATE INDEX IF NOT EXISTS ix_agentregistrations_userid ON agentregistrations (userid);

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

    private static bool IsOwnerLike(string? ownerType)
    {
        var value = ownerType?.Trim().ToLowerInvariant() ?? string.Empty;
        return value.Contains("owner") || value.Contains("builder") || value.Contains("promoter");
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

    private enum ChatSafetyResult
    {
        Property,
        Greeting,
        ContactOrPersonalInfo,
        BlockedOrUnrelated
    }

    private enum ChatRequestedPropertyType
    {
        Any,
        Plot,
        Villa,
        House,
        Apartment,
        Commercial
    }

    private enum ChatAction
    {
        None,
        Save,
        Compare,
        Contact,
        ScheduleVisit
    }

    public sealed record ChatRequest(
        [property: JsonPropertyName("message")] string? Message,
        [property: JsonPropertyName("history")] IReadOnlyList<ChatHistoryMessage>? History);

    public sealed record ChatHistoryMessage(
        [property: JsonPropertyName("role")] string Role,
        [property: JsonPropertyName("content")] string Content);

    private sealed record ChatResponse(
        [property: JsonPropertyName("reply")] string Reply,
        [property: JsonPropertyName("properties")] IReadOnlyList<ChatPropertyDto> Properties,
        [property: JsonPropertyName("moreUrl")] string? MoreUrl);

    private sealed record ChatPropertyDto(
        [property: JsonPropertyName("id")] Guid Id,
        [property: JsonPropertyName("title")] string Title,
        [property: JsonPropertyName("location")] string Location,
        [property: JsonPropertyName("price")] string Price,
        [property: JsonPropertyName("size")] string Size,
        [property: JsonPropertyName("type")] string Type,
        [property: JsonPropertyName("facing")] string Facing,
        [property: JsonPropertyName("approval")] string? Approval,
        [property: JsonPropertyName("bedrooms")] int? Bedrooms,
        [property: JsonPropertyName("bathrooms")] string? Bathrooms,
        [property: JsonPropertyName("description")] string Description,
        [property: JsonPropertyName("detailUrl")] string DetailUrl,
        [property: JsonPropertyName("contactUrl")] string ContactUrl,
        [property: JsonPropertyName("visitUrl")] string VisitUrl);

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
