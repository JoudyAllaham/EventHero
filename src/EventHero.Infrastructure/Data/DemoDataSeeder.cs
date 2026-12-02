using EventHero.Domain.Constants;
using EventHero.Domain.Entities;
using EventHero.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace EventHero.Infrastructure.Data;

// Creates one demo account for each role when the API starts (only if it does not exist yet).
// The emails and passwords come from the "DemoAccounts" section in appsettings.Development.json.
public static class DemoDataSeeder
{
    public static async Task SeedDemoAccountsAsync(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var config = scope.ServiceProvider.GetRequiredService<IConfiguration>();

        foreach (var role in Roles.All)
        {
            var section = config.GetSection($"DemoAccounts:{role}");
            var email = section["Email"];
            var password = section["Password"];
            if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password)) continue;
            if (await users.FindByEmailAsync(email) != null) continue;

            var user = new ApplicationUser
            {
                UserName = email,
                Email = email,
                FullName = section["FullName"] ?? $"Demo {role}",
                PhoneNumber = section["PhoneNumber"]
            };
            var result = await users.CreateAsync(user, password);
            if (result.Succeeded)
                await users.AddToRoleAsync(user, role);
        }

        var db = scope.ServiceProvider.GetRequiredService<EventHeroDbContext>();

        // The demo Admin runs the 5 demo events (1-5) that have no Admin yet, so every control room can be tested.
        // A real event gets its own Admin from the Super Admin.
        var adminEmail = config["DemoAccounts:Admin:Email"];
        var admin = string.IsNullOrWhiteSpace(adminEmail) ? null : await users.FindByEmailAsync(adminEmail);
        if (admin != null)
            foreach (var ev in db.Events.Where(e => e.EventId <= DemoEventCount && e.AdminUserId == null))
                ev.AdminUserId = admin.Id;

        // The demo Field Team member joins every demo team that has no member yet,
        // so a task of any type can be assigned and finished in the demo.
        var teamEmail = config["DemoAccounts:FieldTeam:Email"];
        var member = string.IsNullOrWhiteSpace(teamEmail) ? null : await users.FindByEmailAsync(teamEmail);
        if (member != null)
            foreach (var teamId in db.FieldTeams.Where(t => t.EventId <= DemoEventCount && !t.Members.Any()).Select(t => t.TeamId).ToList())
                db.TeamMembers.Add(new TeamMember { TeamId = teamId, UserId = member.Id });

        await db.SaveChangesAsync();
    }

    private const int DemoEventCount = 5; // the events made by the seed data
}
