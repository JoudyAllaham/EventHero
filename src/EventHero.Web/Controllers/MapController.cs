using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EventHero.Web.Controllers;

// Day 12: the full event map (pins + heatmap). The page calls the EventHero API from the browser with the JWT token.
public class MapController : Controller
{
    private readonly IConfiguration _config;

    public MapController(IConfiguration config) => _config = config;

    // Admin: every report as a pin + the crowd heatmap
    [Authorize(Roles = "Admin,SuperAdmin")]
    public IActionResult Index()
    {
        ViewData["ApiBaseUrl"] = _config["Api:BaseUrl"];
        return View();
    }

    // Day 15: the visitor's report form moved to /Visitor/Report
    public IActionResult Report() => RedirectToAction("Report", "Visitor");
}
