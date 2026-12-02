using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace EventHero.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddEventTypesAndDemoEvents : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Type",
                table: "Events",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "Other");

            migrationBuilder.UpdateData(
                table: "Events",
                keyColumn: "EventId",
                keyValue: 1,
                column: "Type",
                value: "Match");

            migrationBuilder.InsertData(
                table: "Events",
                columns: new[] { "EventId", "AdminUserId", "CenterLatitude", "CenterLongitude", "CreatedAt", "Description", "EndsAt", "EventName", "IsActive", "RadiusMeters", "StartsAt", "Type", "Venue" },
                values: new object[,]
                {
                    { 2, null, 25.3584, 51.526499999999999, new DateTime(2026, 12, 2, 0, 0, 0, 0, DateTimeKind.Utc), "Demo concert.", new DateTime(2027, 1, 31, 23, 59, 0, 0, DateTimeKind.Utc), "Doha Jazz Night", true, 500, new DateTime(2026, 11, 1, 0, 0, 0, 0, DateTimeKind.Utc), "Concert", "Katara Amphitheatre, Doha" },
                    { 3, null, 25.3218, 51.528700000000001, new DateTime(2026, 12, 2, 0, 0, 0, 0, DateTimeKind.Utc), "Demo expo.", new DateTime(2027, 1, 31, 23, 59, 0, 0, DateTimeKind.Utc), "Qatar Tech Expo", true, 500, new DateTime(2026, 11, 1, 0, 0, 0, 0, DateTimeKind.Utc), "Expo", "Doha Exhibition and Convention Center" },
                    { 4, null, 25.300000000000001, 51.530000000000001, new DateTime(2026, 12, 2, 0, 0, 0, 0, DateTimeKind.Utc), "Demo marathon.", new DateTime(2027, 1, 31, 23, 59, 0, 0, DateTimeKind.Utc), "Doha Corniche Run", true, 3000, new DateTime(2026, 11, 1, 0, 0, 0, 0, DateTimeKind.Utc), "Marathon", "Doha Corniche" },
                    { 5, null, 25.289999999999999, 51.531999999999996, new DateTime(2026, 12, 2, 0, 0, 0, 0, DateTimeKind.Utc), "Demo festival.", new DateTime(2027, 1, 31, 23, 59, 0, 0, DateTimeKind.Utc), "Winter Food Festival", true, 600, new DateTime(2026, 11, 1, 0, 0, 0, 0, DateTimeKind.Utc), "Festival", "Hotel Park, Doha" }
                });

            migrationBuilder.InsertData(
                table: "Zones",
                columns: new[] { "ZoneId", "Description", "EventId", "IsActive", "Latitude", "Longitude", "ZoneName" },
                values: new object[,]
                {
                    { 7, "Entrance and tickets", 2, true, 25.356999999999999, 51.525500000000001, "Main Gate" },
                    { 8, "Standing area near the stage", 2, true, 25.358599999999999, 51.526800000000001, "Stage Front" },
                    { 9, "Food and drinks", 2, true, 25.359200000000001, 51.525700000000001, "Food Stalls" },
                    { 10, "First aid point", 2, true, 25.357700000000001, 51.527200000000001, "First Aid" },
                    { 11, "Entrance and badges", 3, true, 25.320900000000002, 51.528300000000002, "Main Entrance" },
                    { 12, "Exhibitors, startups", 3, true, 25.322199999999999, 51.527999999999999, "Hall A" },
                    { 13, "Exhibitors, big companies", 3, true, 25.321400000000001, 51.529400000000003, "Hall B" },
                    { 14, "First aid point", 3, true, 25.322500000000002, 51.529200000000003, "First Aid" },
                    { 15, "Start and finish", 4, true, 25.2896, 51.542000000000002, "Start Line" },
                    { 16, "Water and toilets", 4, true, 25.305, 51.526000000000003, "KM 5 Water Station" },
                    { 17, "Turning point", 4, true, 25.317, 51.519500000000001, "KM 10 Turn" },
                    { 18, "First aid near the finish", 4, true, 25.292999999999999, 51.537999999999997, "Medical Point" },
                    { 19, "Entrance and tickets", 5, true, 25.289300000000001, 51.531100000000002, "Entrance" },
                    { 20, "Food trucks", 5, true, 25.290299999999998, 51.532299999999999, "Food Lane" },
                    { 21, "Games for children", 5, true, 25.290800000000001, 51.531500000000001, "Kids Area" },
                    { 22, "First aid point", 5, true, 25.2897, 51.532800000000002, "First Aid" }
                });

            migrationBuilder.InsertData(
                table: "FieldTeams",
                columns: new[] { "TeamId", "CategoryId", "CreatedAt", "EventId", "IsActive", "Status", "TeamName", "ZoneId" },
                values: new object[,]
                {
                    { 5, 2, new DateTime(2026, 12, 2, 0, 0, 0, 0, DateTimeKind.Utc), 2, true, "Available", "Medical Team - First Aid", 10 },
                    { 6, 1, new DateTime(2026, 12, 2, 0, 0, 0, 0, DateTimeKind.Utc), 2, true, "Available", "Security Team - Main Gate", 7 },
                    { 7, 3, new DateTime(2026, 12, 2, 0, 0, 0, 0, DateTimeKind.Utc), 2, true, "Available", "Cleaning Team - Food Stalls", 9 },
                    { 8, 4, new DateTime(2026, 12, 2, 0, 0, 0, 0, DateTimeKind.Utc), 2, true, "Available", "Lost Person Team - Stage Front", 8 },
                    { 9, 2, new DateTime(2026, 12, 2, 0, 0, 0, 0, DateTimeKind.Utc), 3, true, "Available", "Medical Team - First Aid", 14 },
                    { 10, 1, new DateTime(2026, 12, 2, 0, 0, 0, 0, DateTimeKind.Utc), 3, true, "Available", "Security Team - Main Entrance", 11 },
                    { 11, 3, new DateTime(2026, 12, 2, 0, 0, 0, 0, DateTimeKind.Utc), 3, true, "Available", "Cleaning Team - Hall B", 13 },
                    { 12, 4, new DateTime(2026, 12, 2, 0, 0, 0, 0, DateTimeKind.Utc), 3, true, "Available", "Lost Person Team - Hall A", 12 },
                    { 13, 2, new DateTime(2026, 12, 2, 0, 0, 0, 0, DateTimeKind.Utc), 4, true, "Available", "Medical Team - Medical Point", 18 },
                    { 14, 1, new DateTime(2026, 12, 2, 0, 0, 0, 0, DateTimeKind.Utc), 4, true, "Available", "Security Team - Start Line", 15 },
                    { 15, 3, new DateTime(2026, 12, 2, 0, 0, 0, 0, DateTimeKind.Utc), 4, true, "Available", "Cleaning Team - KM 10 Turn", 17 },
                    { 16, 4, new DateTime(2026, 12, 2, 0, 0, 0, 0, DateTimeKind.Utc), 4, true, "Available", "Lost Person Team - KM 5 Water Station", 16 },
                    { 17, 2, new DateTime(2026, 12, 2, 0, 0, 0, 0, DateTimeKind.Utc), 5, true, "Available", "Medical Team - First Aid", 22 },
                    { 18, 1, new DateTime(2026, 12, 2, 0, 0, 0, 0, DateTimeKind.Utc), 5, true, "Available", "Security Team - Entrance", 19 },
                    { 19, 3, new DateTime(2026, 12, 2, 0, 0, 0, 0, DateTimeKind.Utc), 5, true, "Available", "Cleaning Team - Kids Area", 21 },
                    { 20, 4, new DateTime(2026, 12, 2, 0, 0, 0, 0, DateTimeKind.Utc), 5, true, "Available", "Lost Person Team - Food Lane", 20 }
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "FieldTeams",
                keyColumn: "TeamId",
                keyValue: 5);

            migrationBuilder.DeleteData(
                table: "FieldTeams",
                keyColumn: "TeamId",
                keyValue: 6);

            migrationBuilder.DeleteData(
                table: "FieldTeams",
                keyColumn: "TeamId",
                keyValue: 7);

            migrationBuilder.DeleteData(
                table: "FieldTeams",
                keyColumn: "TeamId",
                keyValue: 8);

            migrationBuilder.DeleteData(
                table: "FieldTeams",
                keyColumn: "TeamId",
                keyValue: 9);

            migrationBuilder.DeleteData(
                table: "FieldTeams",
                keyColumn: "TeamId",
                keyValue: 10);

            migrationBuilder.DeleteData(
                table: "FieldTeams",
                keyColumn: "TeamId",
                keyValue: 11);

            migrationBuilder.DeleteData(
                table: "FieldTeams",
                keyColumn: "TeamId",
                keyValue: 12);

            migrationBuilder.DeleteData(
                table: "FieldTeams",
                keyColumn: "TeamId",
                keyValue: 13);

            migrationBuilder.DeleteData(
                table: "FieldTeams",
                keyColumn: "TeamId",
                keyValue: 14);

            migrationBuilder.DeleteData(
                table: "FieldTeams",
                keyColumn: "TeamId",
                keyValue: 15);

            migrationBuilder.DeleteData(
                table: "FieldTeams",
                keyColumn: "TeamId",
                keyValue: 16);

            migrationBuilder.DeleteData(
                table: "FieldTeams",
                keyColumn: "TeamId",
                keyValue: 17);

            migrationBuilder.DeleteData(
                table: "FieldTeams",
                keyColumn: "TeamId",
                keyValue: 18);

            migrationBuilder.DeleteData(
                table: "FieldTeams",
                keyColumn: "TeamId",
                keyValue: 19);

            migrationBuilder.DeleteData(
                table: "FieldTeams",
                keyColumn: "TeamId",
                keyValue: 20);

            migrationBuilder.DeleteData(
                table: "Zones",
                keyColumn: "ZoneId",
                keyValue: 7);

            migrationBuilder.DeleteData(
                table: "Zones",
                keyColumn: "ZoneId",
                keyValue: 8);

            migrationBuilder.DeleteData(
                table: "Zones",
                keyColumn: "ZoneId",
                keyValue: 9);

            migrationBuilder.DeleteData(
                table: "Zones",
                keyColumn: "ZoneId",
                keyValue: 10);

            migrationBuilder.DeleteData(
                table: "Zones",
                keyColumn: "ZoneId",
                keyValue: 11);

            migrationBuilder.DeleteData(
                table: "Zones",
                keyColumn: "ZoneId",
                keyValue: 12);

            migrationBuilder.DeleteData(
                table: "Zones",
                keyColumn: "ZoneId",
                keyValue: 13);

            migrationBuilder.DeleteData(
                table: "Zones",
                keyColumn: "ZoneId",
                keyValue: 14);

            migrationBuilder.DeleteData(
                table: "Zones",
                keyColumn: "ZoneId",
                keyValue: 15);

            migrationBuilder.DeleteData(
                table: "Zones",
                keyColumn: "ZoneId",
                keyValue: 16);

            migrationBuilder.DeleteData(
                table: "Zones",
                keyColumn: "ZoneId",
                keyValue: 17);

            migrationBuilder.DeleteData(
                table: "Zones",
                keyColumn: "ZoneId",
                keyValue: 18);

            migrationBuilder.DeleteData(
                table: "Zones",
                keyColumn: "ZoneId",
                keyValue: 19);

            migrationBuilder.DeleteData(
                table: "Zones",
                keyColumn: "ZoneId",
                keyValue: 20);

            migrationBuilder.DeleteData(
                table: "Zones",
                keyColumn: "ZoneId",
                keyValue: 21);

            migrationBuilder.DeleteData(
                table: "Zones",
                keyColumn: "ZoneId",
                keyValue: 22);

            migrationBuilder.DeleteData(
                table: "Events",
                keyColumn: "EventId",
                keyValue: 2);

            migrationBuilder.DeleteData(
                table: "Events",
                keyColumn: "EventId",
                keyValue: 3);

            migrationBuilder.DeleteData(
                table: "Events",
                keyColumn: "EventId",
                keyValue: 4);

            migrationBuilder.DeleteData(
                table: "Events",
                keyColumn: "EventId",
                keyValue: 5);

            migrationBuilder.DropColumn(
                name: "Type",
                table: "Events");
        }
    }
}
