using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace EventHero.Web.Services;

// Day 17: one place for "401 -> login page".
// If any API call of this page answered 401 (and the token could not be renewed), the login ended.
public class LoginEndedFilter : IAsyncResultFilter
{
    public const string Key = "eh.login-ended";

    public async Task OnResultExecutionAsync(ResultExecutingContext context, ResultExecutionDelegate next)
    {
        var http = context.HttpContext;
        if (http.Items.ContainsKey(Key))
        {
            await http.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            var back = HttpMethods.IsGet(http.Request.Method) ? http.Request.Path + http.Request.QueryString : null;
            context.Result = new RedirectToActionResult("Login", "Account", new { returnUrl = back });
        }
        await next();
    }
}
