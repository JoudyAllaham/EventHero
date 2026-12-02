using EventHero.Domain.Entities;
using EventHero.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EventHero.Infrastructure.Data;

// Demo data: 4 more events of different kinds, so EventHero is tested as a platform for every event,
// not only a stadium. Each one has its zones and 4 teams (Medical, Security, Cleaning, Lost Person).
// The places are in Doha; the points are close to the real places, not exact.
public partial class EventHeroDbContext
{
    private static void SeedMoreDemoEvents(ModelBuilder b)
    {
        var created = new DateTime(2026, 12, 2, 0, 0, 0, DateTimeKind.Utc);
        var starts = new DateTime(2026, 11, 1, 0, 0, 0, DateTimeKind.Utc);
        var ends = new DateTime(2027, 1, 31, 23, 59, 0, DateTimeKind.Utc); // open for the demo, like the first one

        Event Ev(int id, string name, EventType type, string venue, double lat, double lng, int radius, string about) => new()
        {
            EventId = id, EventName = name, Type = type, Venue = venue, Description = about,
            StartsAt = starts, EndsAt = ends, CenterLatitude = lat, CenterLongitude = lng, RadiusMeters = radius, CreatedAt = created
        };

        b.Entity<Event>().HasData(
            Ev(2, "Doha Jazz Night", EventType.Concert, "Katara Amphitheatre, Doha", 25.3584, 51.5265, 500, "Demo concert."),
            Ev(3, "Qatar Tech Expo", EventType.Expo, "Doha Exhibition and Convention Center", 25.3218, 51.5287, 500, "Demo expo."),
            Ev(4, "Doha Corniche Run", EventType.Marathon, "Doha Corniche", 25.3000, 51.5300, 3000, "Demo marathon."),
            Ev(5, "Winter Food Festival", EventType.Festival, "Hotel Park, Doha", 25.2900, 51.5320, 600, "Demo festival."));

        // Zones 7-22: 4 places in each event
        var zones = new (int Event, string Name, string About, double Lat, double Lng)[]
        {
            (2, "Main Gate", "Entrance and tickets", 25.3570, 51.5255), (2, "Stage Front", "Standing area near the stage", 25.3586, 51.5268),
            (2, "Food Stalls", "Food and drinks", 25.3592, 51.5257), (2, "First Aid", "First aid point", 25.3577, 51.5272),
            (3, "Main Entrance", "Entrance and badges", 25.3209, 51.5283), (3, "Hall A", "Exhibitors, startups", 25.3222, 51.5280),
            (3, "Hall B", "Exhibitors, big companies", 25.3214, 51.5294), (3, "First Aid", "First aid point", 25.3225, 51.5292),
            (4, "Start Line", "Start and finish", 25.2896, 51.5420), (4, "KM 5 Water Station", "Water and toilets", 25.3050, 51.5260),
            (4, "KM 10 Turn", "Turning point", 25.3170, 51.5195), (4, "Medical Point", "First aid near the finish", 25.2930, 51.5380),
            (5, "Entrance", "Entrance and tickets", 25.2893, 51.5311), (5, "Food Lane", "Food trucks", 25.2903, 51.5323),
            (5, "Kids Area", "Games for children", 25.2908, 51.5315), (5, "First Aid", "First aid point", 25.2897, 51.5328)
        };
        b.Entity<Zone>().HasData(zones.Select((z, i) => new Zone
        {
            ZoneId = 7 + i, EventId = z.Event, ZoneName = z.Name, Description = z.About, Latitude = z.Lat, Longitude = z.Lng
        }).ToArray());

        // Teams 5-20: in each event, Medical stands at the first aid point (4th zone), Security at the gate (1st),
        // Cleaning at the food area or a hall (3rd), Lost Person in the busy middle (2nd)
        var kinds = new (int Category, string Name, int ZoneIndex)[] { (2, "Medical", 3), (1, "Security", 0), (3, "Cleaning", 2), (4, "Lost Person", 1) };
        // Day 19: group B of each department stands somewhere else
        var groupB = new Dictionary<string, int> { ["Medical"] = 1, ["Security"] = 2, ["Cleaning"] = 0, ["Lost Person"] = 3 };
        var teams = new List<FieldTeam>();
        for (var e = 0; e < 4; e++)
            foreach (var k in kinds)
            {
                var zone = zones[e * 4 + k.ZoneIndex];
                teams.Add(new FieldTeam
                {
                    TeamId = 5 + teams.Count, EventId = e + 2, TeamName = $"{k.Name} Group A - {zone.Name}",
                    CategoryId = k.Category, ZoneId = 7 + e * 4 + k.ZoneIndex, CreatedAt = created
                });
            }
        // Teams 25-40: the B groups
        var nextId = 25;
        for (var e = 0; e < 4; e++)
            foreach (var k in kinds)
            {
                var zi = groupB[k.Name];
                var zone = zones[e * 4 + zi];
                teams.Add(new FieldTeam
                {
                    TeamId = nextId++, EventId = e + 2, TeamName = $"{k.Name} Group B - {zone.Name}",
                    CategoryId = k.Category, ZoneId = 7 + e * 4 + zi, CreatedAt = created
                });
            }
        b.Entity<FieldTeam>().HasData(teams.ToArray());
    }
}
