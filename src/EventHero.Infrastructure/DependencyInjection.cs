using System.Text;
using EventHero.Application.Auth;
using EventHero.Application.Users;
using EventHero.Application.Categories;
using EventHero.Application.Events;
using EventHero.Application.Incidents;
using EventHero.Application.Teams;
using EventHero.Application.Assignments;
using EventHero.Application.Dashboard;
using EventHero.Application.Ai;
using EventHero.Application.Notifications;
using EventHero.Application.Analytics;
using EventHero.Infrastructure.Analytics;
using EventHero.Application.LostChildren;
using EventHero.Application.Weather;
using EventHero.Application.Integrations;
using EventHero.Infrastructure.Ai;
using EventHero.Infrastructure.Notifications;
using EventHero.Infrastructure.LostChildren;
using EventHero.Infrastructure.Weather;
using EventHero.Infrastructure.Integrations;
using EventHero.Infrastructure.Teams;
using EventHero.Infrastructure.Dashboard;
using EventHero.Infrastructure.Categories;
using EventHero.Infrastructure.Events;
using EventHero.Infrastructure.Incidents;
using EventHero.Infrastructure.Users;
using EventHero.Infrastructure.Auth;
using EventHero.Infrastructure.Data;
using EventHero.Infrastructure.Identity;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;

namespace EventHero.Infrastructure;

// One place that registers everything from the Infrastructure layer.
// Program.cs only calls: builder.Services.AddInfrastructure(builder.Configuration);
public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration config)
    {
        // Database
        services.AddDbContext<EventHeroDbContext>(options =>
            options.UseSqlServer(config.GetConnectionString("DefaultConnection")));

        // Identity: users, roles, hashed passwords
        services.AddIdentityCore<ApplicationUser>(o =>
            {
                o.User.RequireUniqueEmail = true;
                o.Password.RequiredLength = 8;
                o.Password.RequireDigit = true;
                o.Password.RequireUppercase = true;
                o.Password.RequireNonAlphanumeric = false;
                o.Lockout.MaxFailedAccessAttempts = 5;
            })
            .AddRoles<IdentityRole<int>>()
            .AddEntityFrameworkStores<EventHeroDbContext>();

        // JWT
        var jwtSection = config.GetSection("Jwt");
        services.Configure<JwtSettings>(jwtSection);
        var jwt = jwtSection.Get<JwtSettings>() ?? new JwtSettings();
        if (jwt.Key.Length < 32)
            throw new InvalidOperationException("Jwt:Key in appsettings must be at least 32 characters.");

        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(o =>
            {
                o.MapInboundClaims = false;
                o.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidIssuer = jwt.Issuer,
                    ValidateAudience = true,
                    ValidAudience = jwt.Audience,
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.Key)),
                    ValidateLifetime = true,
                    ClockSkew = TimeSpan.FromSeconds(30),
                    RoleClaimType = System.Security.Claims.ClaimTypes.Role,
                    NameClaimType = System.Security.Claims.ClaimTypes.Name
                };

                // SignalR: a WebSocket can't send headers, so the page sends the token in the URL (?access_token=...).
                // We read it from there ONLY for the hub address.
                o.Events = new JwtBearerEvents
                {
                    OnMessageReceived = context =>
                    {
                        var token = context.Request.Query["access_token"];
                        if (!string.IsNullOrEmpty(token) && context.HttpContext.Request.Path.StartsWithSegments("/hubs"))
                            context.Token = token;
                        return Task.CompletedTask;
                    }
                };
            });
        services.AddAuthorization();

        // Our services
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IUserService, UserService>();
        services.AddScoped<IIncidentService, IncidentService>();
        services.AddScoped<IIncidentImageService, IncidentImageService>();
        services.AddScoped<ITeamService, TeamService>();
        services.AddScoped<IAssignmentService, AssignmentService>();
        services.AddScoped<EventHero.Application.Trust.ITrustService, EventHero.Infrastructure.Trust.TrustService>(); // Day 19
        services.AddScoped<EventHero.Application.Reviews.IReviewService, EventHero.Infrastructure.Reviews.ReviewService>(); // Day 19
        services.AddScoped<EventHero.Application.Chat.IChatService, EventHero.Infrastructure.Chat.ChatService>(); // Day 19
        services.AddScoped<IDashboardService, DashboardService>();
        services.AddScoped<IMapService, MapService>();
        services.AddScoped<IAnalyticsService, AnalyticsService>();

        // AI: a typed HttpClient for Gemini (base address + timeout set once here)
        services.AddHttpClient<IAiClient, GeminiAiClient>(c =>
        {
            c.BaseAddress = new Uri(config["Ai:BaseUrl"] ?? "https://generativelanguage.googleapis.com/v1beta/");
            c.Timeout = TimeSpan.FromSeconds(15);
        });
        services.AddScoped<IAiAnalysisService, AiAnalysisService>();

        // Email: a typed HttpClient for Brevo
        services.AddHttpClient<IEmailSender, BrevoEmailSender>(c =>
        {
            c.BaseAddress = new Uri(config["Email:BaseUrl"] ?? "https://api.brevo.com/v3/");
            c.Timeout = TimeSpan.FromSeconds(10);
        });
        services.AddScoped<INotificationService, NotificationService>();

        // Day 14
        services.AddScoped<ILostChildService, LostChildService>();
        services.AddScoped<IDuplicateService, DuplicateService>();

        // Weather: a typed HttpClient for Open-Meteo + the 30-minute background check
        services.AddHttpClient<IWeatherClient, OpenMeteoClient>(c =>
        {
            c.BaseAddress = new Uri(config["Weather:BaseUrl"] ?? "https://api.open-meteo.com/v1/");
            c.Timeout = TimeSpan.FromSeconds(10);
        });
        services.AddScoped<IWeatherService, WeatherService>();
        services.AddHostedService<WeatherBackgroundService>();

        // Testing the outside services. OpenStreetMap asks every app to say who it is (User-Agent).
        services.AddHttpClient("outside", c =>
        {
            c.Timeout = TimeSpan.FromSeconds(10);
            c.DefaultRequestHeaders.UserAgent.ParseAdd("EventHero/1.0 (student project)");
        });
        services.AddScoped<IIntegrationCheckService, IntegrationCheckService>();

        services.AddScoped<IEventService, EventService>();
        services.AddScoped<ICategoryService, CategoryService>();

        return services;
    }
}
