using EventHero.API.Hubs;
using EventHero.API.Middleware;
using EventHero.Application.Notifications;
using EventHero.Application.Incidents;
using EventHero.Infrastructure;
using EventHero.Infrastructure.Data;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.OpenApi;

var builder = WebApplication.CreateBuilder(args);

// Everything from Infrastructure: database, Identity, JWT, AuthService (see DependencyInjection.cs)
builder.Services.AddInfrastructure(builder.Configuration);

// Photos are saved in the "uploads" folder of the API project (not in wwwroot, so they are not public)
builder.Services.AddSingleton(new UploadSettings(Path.Combine(builder.Environment.ContentRootPath, "uploads")));

// Enums travel as words in JSON: "status": "Approved" instead of "status": 1
builder.Services.AddControllers()
    .AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()))
    .ConfigureApiBehaviorOptions(o =>
    {
        // Wrong data (empty title, too short description...) -> 400 with a clear list of what to fix
        o.InvalidModelStateResponseFactory = context =>
        {
            var fields = context.ModelState
                .Where(f => f.Value!.Errors.Count > 0)
                .ToDictionary(f => f.Key, f => f.Value!.Errors.Select(e => e.ErrorMessage).ToArray());
            return new BadRequestObjectResult(new { error = "Some fields are not valid.", fields });
        };
    });

// CORS: the website (EventHero.Web) runs on another address, so the browser must be allowed to call this API.
// Only the addresses in appsettings.json "Cors:WebOrigins" are allowed, not every website.
builder.Services.AddCors(o => o.AddPolicy("Web", p => p
    .WithOrigins(builder.Configuration.GetSection("Cors:WebOrigins").Get<string[]>() ?? [])
    .AllowAnyHeader()
    .AllowAnyMethod()
    .AllowCredentials())); // SignalR's browser client needs this (only our own website is allowed)

// SignalR: live pop-ups (see Hubs/NotificationHub.cs)
builder.Services.AddSignalR();
builder.Services.AddSingleton<IRealtimePusher, SignalRPusher>();
builder.Services.AddSingleton<EventHero.Application.Chat.IChatPusher, SignalRChatPusher>(); // Day 19

// Unexpected errors -> one safe 500 answer (see Middleware/GlobalExceptionHandler.cs)
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddProblemDetails();

// Swagger: a test page for the API, with an "Authorize" button to paste the JWT token
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo { Title = "EventHero API", Version = "v1" });
    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        Description = "Paste the accessToken from /api/auth/login"
    });
    c.AddSecurityRequirement(document => new OpenApiSecurityRequirement
    {
        [new OpenApiSecuritySchemeReference("Bearer", document)] = []
    });
});

var app = builder.Build();

app.UseExceptionHandler(); // first, so it catches errors from everything after it

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();

    // One demo account for each role (Visitor, Admin, FieldTeam)
    await DemoDataSeeder.SeedDemoAccountsAsync(app.Services);
}

app.UseHttpsRedirection();

app.UseCors("Web"); // before auth, so the browser's check request gets an answer

app.UseAuthentication(); // who are you? (reads the JWT token)
app.UseAuthorization();  // are you allowed? (checks the role)

app.MapControllers();
app.MapHub<NotificationHub>("/hubs/notifications").RequireCors("Web");

app.Run();
