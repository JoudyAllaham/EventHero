using System.Security.Claims;
using EventHero.Web.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;

namespace EventHero.Web.Controllers;

// Shared helpers for the website's pages
public abstract class AppController : Controller
{
    protected readonly ApiClient Api;

    protected AppController(ApiClient api) => Api = api;

    protected int CurrentUserId => int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : 0;

    // The API said "who are you?" (the login ended): log out here too and go to the login page
    protected async Task<IActionResult> ReloginAsync()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        // After a button (POST) there is no page to come back to: go to the user's own start page
        var back = HttpMethods.IsGet(Request.Method) ? Request.Path + Request.QueryString : null;
        return RedirectToAction("Login", "Account", new { returnUrl = back });
    }

    // Day 17: the API said "you are not allowed" (403): show the "not allowed" page
    protected IActionResult NotAllowed(string? why)
    {
        Response.StatusCode = StatusCodes.Status403Forbidden;
        ViewData["Why"] = why;
        return View("~/Views/Account/Denied.cshtml");
    }

    // A short message shown once on the next page (green = ok, red = problem)
    protected void Flash(string message, bool ok = true)
    {
        TempData["FlashMessage"] = message;
        TempData["FlashOk"] = ok;
    }
}
