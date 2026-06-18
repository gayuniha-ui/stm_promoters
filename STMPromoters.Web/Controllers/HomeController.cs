using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using STMPromoters.Web.Models;

namespace STMPromoters.Web.Controllers;

public class HomeController : Controller
{
    private readonly IConfiguration _configuration;

    public HomeController(IConfiguration configuration)
    {
        _configuration = configuration;
    }

    public IActionResult Index()
    {
        return View();
    }

    public IActionResult PropertyList()
    {
        return View();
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

    public IActionResult PropertyDetail()
    {
        return View();
    }

    public IActionResult Privacy()
    {
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
