using System.Diagnostics;
using EventHero.Web.Models;
using Microsoft.AspNetCore.Mvc;

namespace EventHero.Web.Controllers;

public class HomeController : Controller
{
    // Everyone lands on their own screen: visitor, control room, or field team
    public IActionResult Index()
    {
        if (User.Identity?.IsAuthenticated != true) return View();
        if (User.IsInRole("Admin") || User.IsInRole("SuperAdmin")) return RedirectToAction("Index", "ControlRoom");
        if (User.IsInRole("FieldTeam")) return RedirectToAction("Index", "Team");
        return RedirectToAction("Report", "Visitor"); // a visitor comes to report: the form first
    }

    public IActionResult Privacy() => View();

    // Day 19: English or Arabic. Saved in a cookie for a year; every page then reads it.
    public IActionResult Lang(string code, string? returnUrl)
    {
        Response.Cookies.Append("eh.lang", code == "ar" ? "ar" : "en", new CookieOptions
        {
            Expires = DateTimeOffset.UtcNow.AddYears(1),
            HttpOnly = true,
            SameSite = SameSiteMode.Lax,
            IsEssential = true
        });
        return LocalRedirect(Url.IsLocalUrl(returnUrl) ? returnUrl! : "/");
    }

    // Day 19 fix: the page for a wrong link, or a page this user may not open
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Status(int code)
    {
        ViewData["Code"] = code;
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error() =>
        View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
}
