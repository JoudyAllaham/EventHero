using EventHero.Web.Services;
using Microsoft.AspNetCore.Authentication.Cookies;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews(o =>
{
    o.Filters.Add<ExpiredFormFilter>();
    o.Filters.Add<LoginEndedFilter>(); // 401 from the API -> login page
});

// Day 15: the website's own login (a cookie). The API's JWT token is kept inside it.
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(o =>
    {
        o.LoginPath = "/Account/Login";
        o.AccessDeniedPath = "/Account/Denied";
        o.Cookie.Name = "EventHero.Web";
        o.Cookie.HttpOnly = true;                       // JavaScript can't read the cookie
        o.Cookie.SecurePolicy = CookieSecurePolicy.Always;
        o.Cookie.SameSite = SameSiteMode.Lax;
        o.SlidingExpiration = true;
    });
builder.Services.AddAuthorization();

// One typed HttpClient to EventHero.API
builder.Services.AddHttpContextAccessor();
builder.Services.AddHttpClient<ApiClient>(c =>
{
    c.BaseAddress = new Uri(builder.Configuration["Api:BaseUrl"] ?? "https://localhost:7067/");
    c.Timeout = TimeSpan.FromSeconds(30);
});

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

// Day 19 fix: a wrong link (404) shows a friendly page, not an empty white page
app.UseStatusCodePagesWithReExecute("/Home/Status", "?code={0}");

app.UseHttpsRedirection();
app.UseRouting();

app.UseAuthentication();

// Renew the API token a minute before it ends, so the page (and its live pop-ups) always get a valid one
app.Use(async (context, next) =>
{
    if (context.User.Identity?.IsAuthenticated == true)
        await context.RequestServices.GetRequiredService<ApiClient>().EnsureFreshTokenAsync();
    await next();
});

app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();
