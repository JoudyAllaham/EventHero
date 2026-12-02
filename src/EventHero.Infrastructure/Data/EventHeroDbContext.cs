using AppRoles = EventHero.Domain.Constants.Roles;
using EventHero.Domain.Entities;
using EventHero.Domain.Enums;
using EventHero.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace EventHero.Infrastructure.Data;

// IdentityDbContext = a normal DbContext + the ready tables for users, roles and passwords.
public partial class EventHeroDbContext : IdentityDbContext<ApplicationUser, IdentityRole<int>, int>
{
    public EventHeroDbContext(DbContextOptions<EventHeroDbContext> options) : base(options) { }

    public DbSet<Category> Categories => Set<Category>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    public DbSet<Event> Events => Set<Event>();
    public DbSet<Zone> Zones => Set<Zone>();
    public DbSet<Incident> Incidents => Set<Incident>();
    public DbSet<IncidentImage> IncidentImages => Set<IncidentImage>();
    public DbSet<FieldTeam> FieldTeams => Set<FieldTeam>();
    public DbSet<TeamMember> TeamMembers => Set<TeamMember>();
    public DbSet<Assignment> Assignments => Set<Assignment>();
    public DbSet<AiAnalysis> AiAnalyses => Set<AiAnalysis>();
    public DbSet<ReportUpdate> ReportUpdates => Set<ReportUpdate>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
    public DbSet<Notification> Notifications => Set<Notification>();
    public DbSet<LostChild> LostChildren => Set<LostChild>();
    public DbSet<WeatherReading> WeatherReadings => Set<WeatherReading>();
    public DbSet<TeamReview> TeamReviews => Set<TeamReview>();
    public DbSet<ReportMessage> ReportMessages => Set<ReportMessage>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Short table names, the same as in our ERD (instead of AspNetUsers, AspNetRoles...)
        modelBuilder.Entity<ApplicationUser>(u =>
        {
            u.ToTable("Users");
            u.Property(x => x.Id).HasColumnName("UserId");
            u.Property(x => x.FullName).HasMaxLength(100).IsRequired();
            u.Property(x => x.PhoneNumber).HasMaxLength(20);
            // One phone number = one account
            u.HasIndex(x => x.PhoneNumber).IsUnique().HasFilter("[PhoneNumber] IS NOT NULL");
            u.Property(x => x.StrikeCount).HasDefaultValue(0);
        });
        modelBuilder.Entity<IdentityRole<int>>(r =>
        {
            r.ToTable("Roles");
            r.Property(x => x.Id).HasColumnName("RoleId");
        });
        modelBuilder.Entity<IdentityUserRole<int>>().ToTable("UserRoles");
        modelBuilder.Entity<IdentityUserClaim<int>>().ToTable("UserClaims");
        modelBuilder.Entity<IdentityUserLogin<int>>().ToTable("UserLogins");
        modelBuilder.Entity<IdentityUserToken<int>>().ToTable("UserTokens");
        modelBuilder.Entity<IdentityRoleClaim<int>>().ToTable("RoleClaims");

        modelBuilder.Entity<RefreshToken>(t =>
        {
            t.Property(x => x.TokenHash).HasMaxLength(128).IsRequired();
            t.HasIndex(x => x.TokenHash).IsUnique();
            t.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Category>(c =>
        {
            c.Property(x => x.CategoryName).HasMaxLength(50).IsRequired();
            c.Property(x => x.Description).HasMaxLength(250);
        });

        modelBuilder.Entity<Event>(e =>
        {
            e.Property(x => x.EventName).HasMaxLength(100).IsRequired();
            e.Property(x => x.Type).HasConversion<string>().HasMaxLength(20).HasDefaultValue(EventType.Other);
            e.Property(x => x.Venue).HasMaxLength(150).IsRequired();
            e.Property(x => x.Description).HasMaxLength(500);
            // The event's Admin is a user. Deleting a user must not delete the event.
            e.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.AdminUserId).OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<Zone>(z =>
        {
            z.Property(x => x.ZoneName).HasMaxLength(50).IsRequired();
            z.Property(x => x.Description).HasMaxLength(250);
            z.HasOne(x => x.Event).WithMany(e => e.Zones).HasForeignKey(x => x.EventId).OnDelete(DeleteBehavior.Cascade);
            // No two zones with the same name in one event
            z.HasIndex(x => new { x.EventId, x.ZoneName }).IsUnique();
        });

        modelBuilder.Entity<Incident>(i =>
        {
            i.Property(x => x.ReferenceNumber).HasMaxLength(20).IsRequired();
            i.HasIndex(x => x.ReferenceNumber).IsUnique();
            i.Property(x => x.Title).HasMaxLength(100).IsRequired();
            i.Property(x => x.Description).HasMaxLength(1000).IsRequired();
            i.Property(x => x.LocationDetails).HasMaxLength(200);
            i.Property(x => x.ContactPhone).HasMaxLength(20);
            // Save status and priority as words ("New", "Critical"), easier to read in SSMS
            i.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);
            i.Property(x => x.Priority).HasConversion<string>().HasMaxLength(20);

            // Restrict = a category, event, zone or user that has reports can't be deleted
            i.HasOne(x => x.Category).WithMany().HasForeignKey(x => x.CategoryId).OnDelete(DeleteBehavior.Restrict);
            i.HasOne(x => x.Event).WithMany().HasForeignKey(x => x.EventId).OnDelete(DeleteBehavior.Restrict);
            i.HasOne(x => x.Zone).WithMany().HasForeignKey(x => x.ZoneId).OnDelete(DeleteBehavior.Restrict);
            i.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.ReporterId).OnDelete(DeleteBehavior.Restrict);

            i.HasIndex(x => new { x.EventId, x.Status });
        });

        modelBuilder.Entity<IncidentImage>(img =>
        {
            img.ToTable("IncidentImages");
            img.HasKey(x => x.ImageId);
            img.Property(x => x.FilePath).HasMaxLength(300).IsRequired();
            img.Property(x => x.ImageType).HasConversion<string>().HasMaxLength(10);

            // Cascade = deleting a report deletes its photo rows too
            img.HasOne(x => x.Incident).WithMany(i => i.Images).HasForeignKey(x => x.IncidentId).OnDelete(DeleteBehavior.Cascade);
            img.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.UploadedById).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<FieldTeam>(t =>
        {
            t.HasKey(x => x.TeamId);
            t.Property(x => x.TeamName).HasMaxLength(100).IsRequired();
            t.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);
            t.HasIndex(x => new { x.EventId, x.TeamName }).IsUnique(); // no two teams with the same name in one event
            t.HasOne(x => x.Event).WithMany().HasForeignKey(x => x.EventId).OnDelete(DeleteBehavior.Restrict);
            t.HasOne(x => x.Category).WithMany().HasForeignKey(x => x.CategoryId).OnDelete(DeleteBehavior.Restrict);
            t.HasOne(x => x.Zone).WithMany().HasForeignKey(x => x.ZoneId).OnDelete(DeleteBehavior.Restrict);
        });

        // The join table of the many-to-many: (TeamId, UserId) together is the key
        modelBuilder.Entity<TeamMember>(m =>
        {
            m.HasKey(x => new { x.TeamId, x.UserId });
            m.HasOne(x => x.Team).WithMany(t => t.Members).HasForeignKey(x => x.TeamId).OnDelete(DeleteBehavior.Cascade);
            m.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Assignment>(a =>
        {
            a.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);
            a.Property(x => x.Notes).HasMaxLength(500);
            a.HasOne(x => x.Incident).WithMany().HasForeignKey(x => x.IncidentId).OnDelete(DeleteBehavior.Restrict);
            a.HasOne(x => x.Team).WithMany().HasForeignKey(x => x.TeamId).OnDelete(DeleteBehavior.Restrict);
            a.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.AssignedById).OnDelete(DeleteBehavior.Restrict);
            a.HasIndex(x => new { x.TeamId, x.Status });
            a.Property(x => x.Kind).HasConversion<string>().HasMaxLength(10).HasDefaultValue(AssignmentKind.Fix);
        });

        // Day 19: one review (1-5 stars) per resolved report
        modelBuilder.Entity<TeamReview>(r =>
        {
            r.HasKey(x => x.ReviewId);
            r.Property(x => x.Comment).HasMaxLength(500);
            r.ToTable(t => t.HasCheckConstraint("CK_TeamReviews_Stars", "[Stars] BETWEEN 1 AND 5"));
            r.HasIndex(x => x.IncidentId).IsUnique();
            r.HasIndex(x => new { x.EventId, x.TeamId });
            r.HasOne(x => x.Incident).WithMany().HasForeignKey(x => x.IncidentId).OnDelete(DeleteBehavior.Cascade);
            r.HasOne(x => x.Event).WithMany().HasForeignKey(x => x.EventId).OnDelete(DeleteBehavior.Restrict);
            r.HasOne(x => x.Team).WithMany().HasForeignKey(x => x.TeamId).OnDelete(DeleteBehavior.Restrict);
            r.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.ReviewerId).OnDelete(DeleteBehavior.Restrict);
        });

        // Day 19: the group chat of a report
        modelBuilder.Entity<ReportMessage>(m =>
        {
            m.ToTable("ReportMessages");
            m.HasKey(x => x.MessageId);
            m.Property(x => x.Text).HasMaxLength(500).IsRequired();
            m.HasIndex(x => new { x.IncidentId, x.CreatedAt });
            m.HasOne(x => x.Incident).WithMany().HasForeignKey(x => x.IncidentId).OnDelete(DeleteBehavior.Cascade);
            m.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<AiAnalysis>(a =>
        {
            a.ToTable("AIAnalyses");
            a.HasKey(x => x.AnalysisId);
            a.Property(x => x.Kind).HasMaxLength(20).IsRequired();
            a.Property(x => x.Reason).HasMaxLength(300);
            a.Property(x => x.SuggestedPriority).HasConversion<string>().HasMaxLength(20);
            a.Property(x => x.Summary).HasMaxLength(200);
            a.Property(x => x.Model).HasMaxLength(50).IsRequired();
            // Cascade = deleting a report deletes its AI results too
            a.HasOne(x => x.Incident).WithMany().HasForeignKey(x => x.IncidentId).OnDelete(DeleteBehavior.Cascade);
            a.HasOne(x => x.SuggestedCategory).WithMany().HasForeignKey(x => x.SuggestedCategoryId).OnDelete(DeleteBehavior.Restrict);
            a.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.DecidedById).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<ReportUpdate>(u =>
        {
            u.ToTable("ReportUpdates");
            u.HasKey(x => x.UpdateId);
            u.Property(x => x.OldStatus).HasMaxLength(20);
            u.Property(x => x.NewStatus).HasMaxLength(20).IsRequired();
            u.Property(x => x.Note).HasMaxLength(500);
            u.HasIndex(x => new { x.IncidentId, x.CreatedAt });
            // Cascade = deleting a report deletes its story too
            u.HasOne(x => x.Incident).WithMany().HasForeignKey(x => x.IncidentId).OnDelete(DeleteBehavior.Cascade);
            u.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<AuditLog>(l =>
        {
            l.ToTable("AuditLogs");
            l.HasKey(x => x.LogId);
            l.Property(x => x.Action).HasMaxLength(50).IsRequired();
            l.Property(x => x.EntityName).HasMaxLength(50).IsRequired();
            l.Property(x => x.Details).HasMaxLength(500);
            l.HasIndex(x => x.CreatedAt);
            // No foreign key to Users on purpose: the log must stay even if a user is deleted
        });

        modelBuilder.Entity<Notification>(n =>
        {
            n.ToTable("Notifications");
            n.HasKey(x => x.NotificationId);
            n.Property(x => x.Type).HasMaxLength(30).IsRequired();
            n.Property(x => x.Title).HasMaxLength(100).IsRequired();
            n.Property(x => x.Message).HasMaxLength(500).IsRequired();
            // Fast "my unread notifications"
            n.HasIndex(x => new { x.UserId, x.IsRead, x.CreatedAt });
            n.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
            n.HasOne<Incident>().WithMany().HasForeignKey(x => x.IncidentId).OnDelete(DeleteBehavior.SetNull);
            n.Property(x => x.ImageUrl).HasMaxLength(200);
        });

        // Day 14: a report merged into another one (same problem)
        modelBuilder.Entity<Incident>()
            .HasOne<Incident>().WithMany().HasForeignKey(x => x.DuplicateOfIncidentId).OnDelete(DeleteBehavior.NoAction);

        modelBuilder.Entity<LostChild>(c =>
        {
            c.ToTable("LostChildren");
            c.HasKey(x => x.IncidentId); // one-to-one with the report
            c.Property(x => x.ChildName).HasMaxLength(60).IsRequired();
            c.Property(x => x.Clothes).HasMaxLength(200).IsRequired();
            c.HasOne(x => x.Incident).WithOne().HasForeignKey<LostChild>(x => x.IncidentId).OnDelete(DeleteBehavior.Cascade);
            c.HasOne(x => x.LastSeenZone).WithMany().HasForeignKey(x => x.LastSeenZoneId).OnDelete(DeleteBehavior.Restrict);
            c.HasIndex(x => x.IsFound);
        });

        modelBuilder.Entity<WeatherReading>(w =>
        {
            w.ToTable("WeatherReadings");
            w.HasKey(x => x.ReadingId);
            w.HasIndex(x => new { x.EventId, x.CheckedAt });
            w.HasOne(x => x.Event).WithMany().HasForeignKey(x => x.EventId).OnDelete(DeleteBehavior.Cascade);
        });

        // Seed data: one demo event (open for testing until the end of January 2027) and its zones
        modelBuilder.Entity<Event>().HasData(new Event
        {
            EventId = 1,
            EventName = "EventHero Demo Final",
            Type = EventType.Match,
            Venue = "Lusail Stadium, Doha",
            Description = "Demo event for testing EventHero.",
            StartsAt = new DateTime(2026, 11, 1, 0, 0, 0, DateTimeKind.Utc),
            EndsAt = new DateTime(2027, 1, 31, 23, 59, 0, DateTimeKind.Utc),
            CenterLatitude = 25.4206,
            CenterLongitude = 51.4903,
            RadiusMeters = 1500,
            CreatedAt = new DateTime(2026, 11, 27, 0, 0, 0, DateTimeKind.Utc)
        });
        modelBuilder.Entity<Zone>().HasData(
            new Zone { ZoneId = 1, EventId = 1, ZoneName = "Gate 1", Description = "Main entrance, south side", Latitude = 25.4180, Longitude = 51.4903 },
            new Zone { ZoneId = 2, EventId = 1, ZoneName = "Gate 5", Description = "North entrance", Latitude = 25.4232, Longitude = 51.4903 },
            new Zone { ZoneId = 3, EventId = 1, ZoneName = "North Stand", Description = "Seating, north side", Latitude = 25.4220, Longitude = 51.4900 },
            new Zone { ZoneId = 4, EventId = 1, ZoneName = "Food Court", Description = "Food and drinks area", Latitude = 25.4200, Longitude = 51.4925 },
            new Zone { ZoneId = 5, EventId = 1, ZoneName = "Parking A", Description = "Main car park", Latitude = 25.4165, Longitude = 51.4880 },
            new Zone { ZoneId = 6, EventId = 1, ZoneName = "Medical Tent", Description = "First aid point", Latitude = 25.4195, Longitude = 51.4885 }
        );

        // Seed data: 4 demo field teams for the demo event, each standing in one zone
        var teamsCreated = new DateTime(2026, 11, 28, 0, 0, 0, DateTimeKind.Utc);
        modelBuilder.Entity<FieldTeam>().HasData(
            new FieldTeam { TeamId = 1, EventId = 1, TeamName = "Medical Group A - Medical Tent", CategoryId = 2, ZoneId = 6, CreatedAt = teamsCreated },
            new FieldTeam { TeamId = 2, EventId = 1, TeamName = "Security Group A - Gate 1", CategoryId = 1, ZoneId = 1, CreatedAt = teamsCreated },
            new FieldTeam { TeamId = 3, EventId = 1, TeamName = "Cleaning Group A - Food Court", CategoryId = 3, ZoneId = 4, CreatedAt = teamsCreated },
            new FieldTeam { TeamId = 4, EventId = 1, TeamName = "Lost Person Group A - Gate 5", CategoryId = 4, ZoneId = 2, CreatedAt = teamsCreated },
            // Day 19: every department has a second group in another place, so two reports at once are both covered
            new FieldTeam { TeamId = 21, EventId = 1, TeamName = "Medical Group B - North Stand", CategoryId = 2, ZoneId = 3, CreatedAt = teamsCreated },
            new FieldTeam { TeamId = 22, EventId = 1, TeamName = "Security Group B - Gate 5", CategoryId = 1, ZoneId = 2, CreatedAt = teamsCreated },
            new FieldTeam { TeamId = 23, EventId = 1, TeamName = "Cleaning Group B - Parking A", CategoryId = 3, ZoneId = 5, CreatedAt = teamsCreated },
            new FieldTeam { TeamId = 24, EventId = 1, TeamName = "Lost Person Group B - North Stand", CategoryId = 4, ZoneId = 3, CreatedAt = teamsCreated }
        );

        SeedMoreDemoEvents(modelBuilder);

        // Seed data: the 4 roles
        modelBuilder.Entity<IdentityRole<int>>().HasData(
            new IdentityRole<int> { Id = 1, Name = AppRoles.Visitor, NormalizedName = "VISITOR", ConcurrencyStamp = "role-visitor" },
            new IdentityRole<int> { Id = 2, Name = AppRoles.Admin, NormalizedName = "ADMIN", ConcurrencyStamp = "role-admin" },
            new IdentityRole<int> { Id = 3, Name = AppRoles.FieldTeam, NormalizedName = "FIELDTEAM", ConcurrencyStamp = "role-fieldteam" },
            new IdentityRole<int> { Id = 4, Name = AppRoles.SuperAdmin, NormalizedName = "SUPERADMIN", ConcurrencyStamp = "role-superadmin" }
        );

        // Seed data: the 8 report types that exist from day one
        modelBuilder.Entity<Category>().HasData(
            new Category { CategoryId = 1, CategoryName = "Security", Description = "Fights, suspicious people or bags, unsafe behavior" },
            new Category { CategoryId = 2, CategoryName = "Medical", Description = "Injuries, fainting, anyone who needs a medic" },
            new Category { CategoryId = 3, CategoryName = "Cleaning", Description = "Spills, garbage, dirty or blocked areas" },
            new Category { CategoryId = 4, CategoryName = "Lost Person", Description = "Lost child or lost person, always critical" },
            new Category { CategoryId = 5, CategoryName = "Crowd / Congestion", Description = "Overcrowded gates, stands or exits" },
            new Category { CategoryId = 6, CategoryName = "Fire or Smoke", Description = "Fire, smoke or burning smell" },
            new Category { CategoryId = 7, CategoryName = "Facility Damage", Description = "Broken seats, doors, lights or toilets" },
            new Category { CategoryId = 8, CategoryName = "Other", Description = "Anything that does not fit the other types" }
        );
    }
}
