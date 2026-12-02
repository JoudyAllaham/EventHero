using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using EventHero.API.Controllers;
using EventHero.Application.Ai;
using EventHero.Application.Auth;
using EventHero.Application.Incidents;
using EventHero.Application.Notifications;
using EventHero.Domain.Entities;
using EventHero.Domain.Enums;
using EventHero.Infrastructure;
using EventHero.Infrastructure.Data;
using EventHero.Infrastructure.Identity;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace EventHero.Tests;

// A small empty database in memory. Every test gets a new one; the real database is never touched.
public sealed class TestDb : IDisposable
{
    private readonly SqliteConnection _connection = new("DataSource=:memory:");
    public EventHeroDbContext Db { get; }

    public const int AdminId = 1, VisitorId = 2, MedicId = 3;
    public const double Lat = 25.4206, Lng = 51.4903; // the center of the event

    public TestDb()
    {
        _connection.Open();
        Db = new EventHeroDbContext(new DbContextOptionsBuilder<EventHeroDbContext>().UseSqlite(_connection).Options);
        Db.Database.EnsureCreated();
        foreach (var (id, name) in new[] { (AdminId, "admin"), (VisitorId, "visitor"), (MedicId, "medic") })
            Db.Users.Add(new ApplicationUser { Id = id, FullName = name, UserName = name, Email = name + "@x.test", PhoneNumber = "0" + id });
        var ev = Db.Events.Find(1)!;
        ev.AdminUserId = AdminId;
        ev.StartsAt = DateTime.UtcNow.AddDays(-1); // always running, whatever today's date is
        ev.EndsAt = DateTime.UtcNow.AddDays(1);
        Db.TeamMembers.Add(new TeamMember { TeamId = 1, UserId = MedicId });
        Db.SaveChanges();
    }

    public Incident Add(string title = "Spilled drink on stairs", int category = 3, double meters = 0, int minutesAgo = 0,
                        IncidentStatus status = IncidentStatus.New, IncidentPriority priority = IncidentPriority.Medium)
    {
        var i = new Incident
        {
            ReferenceNumber = Guid.NewGuid().ToString("N")[..16], Title = title, Description = title, CategoryId = category, EventId = 1,
            Latitude = Lat + meters / 111_195, Longitude = Lng, Status = status, Priority = priority,
            ReporterId = VisitorId, CreatedAt = DateTime.UtcNow.AddMinutes(-minutesAgo)
        };
        Db.Incidents.Add(i);
        Db.SaveChanges();
        return i;
    }

    public void Dispose()
    {
        Db.Dispose();
        _connection.Dispose();
    }
}

// A pretend AI: gives the answers we choose. No internet.
public class FakeAi : IAiClient
{
    public bool IsConfigured { get; set; } = true;
    public string? Category { get; set; }
    public string? Priority { get; set; }
    public string? Summary { get; set; }
    public double? Similarity { get; set; }

    public Task<AiClassification?> ClassifyAsync(string title, string description, IReadOnlyList<string> categoryNames, CancellationToken ct = default) =>
        Task.FromResult(Category == null ? null : new AiClassification(Category, 0.9, "why", "fake"));
    public Task<AiPriority?> PrioritizeAsync(string title, string description, CancellationToken ct = default) =>
        Task.FromResult(Priority == null ? null : new AiPriority(Priority, 0.9, "why", "fake"));
    public Task<AiSummary?> SummarizeAsync(string title, string description, CancellationToken ct = default) =>
        Task.FromResult(Summary == null ? null : new AiSummary(Summary, "fake"));
    public Task<IList<AiSimilarity>?> CompareAsync(string title, string description, IReadOnlyList<CompareItem> candidates, CancellationToken ct = default) =>
        Task.FromResult<IList<AiSimilarity>?>(Similarity == null ? null : candidates.Select(c => new AiSimilarity(c.Id, Similarity.Value, "why")).ToList());
}

// A pretend internet: answers what the test says, and remembers the request
public class FakeInternet(Func<HttpRequestMessage, HttpResponseMessage> answer) : HttpMessageHandler
{
    public HttpRequestMessage? Request { get; private set; }
    public string Body { get; private set; } = "";

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
    {
        Request = request;
        Body = request.Content == null ? "" : await request.Content.ReadAsStringAsync(ct);
        return answer(request);
    }

    public static FakeInternet Says(HttpStatusCode code, string body = "") => new(_ => new HttpResponseMessage(code) { Content = new StringContent(body) });
    public static FakeInternet IsDown() => new(_ => throw new HttpRequestException("no internet"));
    public static FakeInternet IsTooSlow() => new(_ => throw new TaskCanceledException("timeout"));
    public HttpClient Client() => new(this) { BaseAddress = new Uri("https://fake.test/") };
}

public class NoPush : IRealtimePusher
{
    public Task PushAsync(int userId, NotificationDto notification) => Task.CompletedTask;
}

// The REAL controllers, services, login and roles, on a random port with the memory database.
// No key of the outside services, and no real account: everything here is made up for the tests.
public sealed class ApiFixture : IAsyncLifetime
{
    public const string Issuer = "EventHero.API", Audience = "EventHero.Web", JwtKey = "only-for-tests-only-for-tests-only-for-tests";
    public const string Password = "Only4Tests!";

    private readonly SqliteConnection _connection = new("DataSource=api-tests;Mode=Memory;Cache=Shared");
    private readonly string _uploads = Path.Combine(Path.GetTempPath(), "eh-tests-" + Guid.NewGuid().ToString("N"));
    private WebApplication _app = null!;
    private Uri _base = null!;
    private readonly Dictionary<string, AuthResponse> _logins = [];

    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };

    public async Task InitializeAsync()
    {
        _connection.Open();
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions { EnvironmentName = "Testing" });
        builder.Configuration.Sources.Clear(); // never read the real settings or secrets
        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:DefaultConnection"] = "Server=unused",
            ["Jwt:Issuer"] = Issuer, ["Jwt:Audience"] = Audience, ["Jwt:Key"] = JwtKey,
            ["DemoAccounts:Visitor:Email"] = "visitor@x.test", ["DemoAccounts:Visitor:Password"] = Password,
            ["DemoAccounts:Admin:Email"] = "admin@x.test", ["DemoAccounts:Admin:Password"] = Password,
            ["DemoAccounts:FieldTeam:Email"] = "team@x.test", ["DemoAccounts:FieldTeam:Password"] = Password,
            ["DemoAccounts:SuperAdmin:Email"] = "super@x.test", ["DemoAccounts:SuperAdmin:Password"] = Password
        });
        builder.Logging.ClearProviders();
        builder.WebHost.UseKestrel().UseUrls("http://127.0.0.1:0");

        builder.Services.AddInfrastructure(builder.Configuration);
        builder.Services.RemoveAll<DbContextOptions<EventHeroDbContext>>();
        builder.Services.RemoveAll<IDbContextOptionsConfiguration<EventHeroDbContext>>();
        builder.Services.AddDbContext<EventHeroDbContext>(o => o.UseSqlite(_connection.ConnectionString));
        builder.Services.RemoveAll<IHostedService>(); // no weather check in the background
        builder.Services.AddSingleton<IRealtimePusher, NoPush>();
        builder.Services.AddSingleton(new UploadSettings(_uploads));
        builder.Services.AddControllers().AddApplicationPart(typeof(ReportsController).Assembly)
            .AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

        _app = builder.Build();
        _app.UseAuthentication();
        _app.UseAuthorization();
        _app.MapControllers();

        using (var scope = _app.Services.CreateScope())
            await scope.ServiceProvider.GetRequiredService<EventHeroDbContext>().Database.EnsureCreatedAsync();
        await DemoDataSeeder.SeedDemoAccountsAsync(_app.Services);
        await InDbAsync(async db =>
        {
            var ev = (await db.Events.FindAsync(1))!;
            ev.StartsAt = DateTime.UtcNow.AddDays(-1);
            ev.EndsAt = DateTime.UtcNow.AddDays(1);
            await db.SaveChangesAsync();
        });

        await _app.StartAsync();
        _base = new Uri(_app.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>()!.Addresses.First());
        foreach (var who in new[] { "visitor", "admin", "team", "super" })
            _logins[who] = (await (await Client().PostAsJsonAsync("api/auth/login", new { email = who + "@x.test", password = Password }))
                .EnsureSuccessStatusCode().Content.ReadFromJsonAsync<AuthResponse>(Json))!;
    }

    public HttpClient Client(string? token = null)
    {
        var c = new HttpClient { BaseAddress = _base };
        if (token != null) c.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return c;
    }

    public HttpClient As(string who) => Client(_logins[who].AccessToken);
    public AuthResponse Login(string who) => _logins[who];

    public async Task InDbAsync(Func<EventHeroDbContext, Task> work)
    {
        using var scope = _app.Services.CreateScope();
        await work(scope.ServiceProvider.GetRequiredService<EventHeroDbContext>());
    }

    public static object Report(int category = 2, double lat = TestDb.Lat) => new
    {
        eventId = 1, title = "Man fainted", description = "A man fainted near the food court", categoryId = category, latitude = lat, longitude = TestDb.Lng
    };

    public async Task<IncidentDto> SendReportAsync(int category = 2)
    {
        var r = await As("visitor").PostAsJsonAsync("api/incidents", Report(category));
        Assert.Equal(HttpStatusCode.Created, r.StatusCode);
        return (await r.Content.ReadFromJsonAsync<IncidentDto>(Json))!;
    }

    public async Task DisposeAsync()
    {
        await _app.DisposeAsync();
        _connection.Dispose();
        if (Directory.Exists(_uploads)) Directory.Delete(_uploads, recursive: true);
    }
}
