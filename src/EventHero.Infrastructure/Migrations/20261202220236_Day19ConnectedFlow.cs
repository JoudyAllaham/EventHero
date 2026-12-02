using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace EventHero.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class Day19ConnectedFlow : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsLivePhoto",
                table: "IncidentImages",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "CheckIsReal",
                table: "Assignments",
                type: "bit",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Kind",
                table: "Assignments",
                type: "nvarchar(10)",
                maxLength: 10,
                nullable: false,
                defaultValue: "Fix");

            migrationBuilder.CreateTable(
                name: "TeamReviews",
                columns: table => new
                {
                    ReviewId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    IncidentId = table.Column<int>(type: "int", nullable: false),
                    EventId = table.Column<int>(type: "int", nullable: false),
                    TeamId = table.Column<int>(type: "int", nullable: false),
                    ReviewerId = table.Column<int>(type: "int", nullable: false),
                    Stars = table.Column<int>(type: "int", nullable: false),
                    Comment = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TeamReviews", x => x.ReviewId);
                    table.CheckConstraint("CK_TeamReviews_Stars", "[Stars] BETWEEN 1 AND 5");
                    table.ForeignKey(
                        name: "FK_TeamReviews_Events_EventId",
                        column: x => x.EventId,
                        principalTable: "Events",
                        principalColumn: "EventId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_TeamReviews_FieldTeams_TeamId",
                        column: x => x.TeamId,
                        principalTable: "FieldTeams",
                        principalColumn: "TeamId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_TeamReviews_Incidents_IncidentId",
                        column: x => x.IncidentId,
                        principalTable: "Incidents",
                        principalColumn: "IncidentId",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_TeamReviews_Users_ReviewerId",
                        column: x => x.ReviewerId,
                        principalTable: "Users",
                        principalColumn: "UserId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.UpdateData(
                table: "FieldTeams",
                keyColumn: "TeamId",
                keyValue: 1,
                column: "TeamName",
                value: "Medical Group A - Medical Tent");

            migrationBuilder.UpdateData(
                table: "FieldTeams",
                keyColumn: "TeamId",
                keyValue: 2,
                column: "TeamName",
                value: "Security Group A - Gate 1");

            migrationBuilder.UpdateData(
                table: "FieldTeams",
                keyColumn: "TeamId",
                keyValue: 3,
                column: "TeamName",
                value: "Cleaning Group A - Food Court");

            migrationBuilder.UpdateData(
                table: "FieldTeams",
                keyColumn: "TeamId",
                keyValue: 4,
                column: "TeamName",
                value: "Lost Person Group A - Gate 5");

            migrationBuilder.UpdateData(
                table: "FieldTeams",
                keyColumn: "TeamId",
                keyValue: 5,
                column: "TeamName",
                value: "Medical Group A - First Aid");

            migrationBuilder.UpdateData(
                table: "FieldTeams",
                keyColumn: "TeamId",
                keyValue: 6,
                column: "TeamName",
                value: "Security Group A - Main Gate");

            migrationBuilder.UpdateData(
                table: "FieldTeams",
                keyColumn: "TeamId",
                keyValue: 7,
                column: "TeamName",
                value: "Cleaning Group A - Food Stalls");

            migrationBuilder.UpdateData(
                table: "FieldTeams",
                keyColumn: "TeamId",
                keyValue: 8,
                column: "TeamName",
                value: "Lost Person Group A - Stage Front");

            migrationBuilder.UpdateData(
                table: "FieldTeams",
                keyColumn: "TeamId",
                keyValue: 9,
                column: "TeamName",
                value: "Medical Group A - First Aid");

            migrationBuilder.UpdateData(
                table: "FieldTeams",
                keyColumn: "TeamId",
                keyValue: 10,
                column: "TeamName",
                value: "Security Group A - Main Entrance");

            migrationBuilder.UpdateData(
                table: "FieldTeams",
                keyColumn: "TeamId",
                keyValue: 11,
                column: "TeamName",
                value: "Cleaning Group A - Hall B");

            migrationBuilder.UpdateData(
                table: "FieldTeams",
                keyColumn: "TeamId",
                keyValue: 12,
                column: "TeamName",
                value: "Lost Person Group A - Hall A");

            migrationBuilder.UpdateData(
                table: "FieldTeams",
                keyColumn: "TeamId",
                keyValue: 13,
                column: "TeamName",
                value: "Medical Group A - Medical Point");

            migrationBuilder.UpdateData(
                table: "FieldTeams",
                keyColumn: "TeamId",
                keyValue: 14,
                column: "TeamName",
                value: "Security Group A - Start Line");

            migrationBuilder.UpdateData(
                table: "FieldTeams",
                keyColumn: "TeamId",
                keyValue: 15,
                column: "TeamName",
                value: "Cleaning Group A - KM 10 Turn");

            migrationBuilder.UpdateData(
                table: "FieldTeams",
                keyColumn: "TeamId",
                keyValue: 16,
                column: "TeamName",
                value: "Lost Person Group A - KM 5 Water Station");

            migrationBuilder.UpdateData(
                table: "FieldTeams",
                keyColumn: "TeamId",
                keyValue: 17,
                column: "TeamName",
                value: "Medical Group A - First Aid");

            migrationBuilder.UpdateData(
                table: "FieldTeams",
                keyColumn: "TeamId",
                keyValue: 18,
                column: "TeamName",
                value: "Security Group A - Entrance");

            migrationBuilder.UpdateData(
                table: "FieldTeams",
                keyColumn: "TeamId",
                keyValue: 19,
                column: "TeamName",
                value: "Cleaning Group A - Kids Area");

            migrationBuilder.UpdateData(
                table: "FieldTeams",
                keyColumn: "TeamId",
                keyValue: 20,
                column: "TeamName",
                value: "Lost Person Group A - Food Lane");

            migrationBuilder.InsertData(
                table: "FieldTeams",
                columns: new[] { "TeamId", "CategoryId", "CreatedAt", "EventId", "IsActive", "Status", "TeamName", "ZoneId" },
                values: new object[,]
                {
                    { 21, 2, new DateTime(2026, 11, 28, 0, 0, 0, 0, DateTimeKind.Utc), 1, true, "Available", "Medical Group B - North Stand", 3 },
                    { 22, 1, new DateTime(2026, 11, 28, 0, 0, 0, 0, DateTimeKind.Utc), 1, true, "Available", "Security Group B - Gate 5", 2 },
                    { 23, 3, new DateTime(2026, 11, 28, 0, 0, 0, 0, DateTimeKind.Utc), 1, true, "Available", "Cleaning Group B - Parking A", 5 },
                    { 24, 4, new DateTime(2026, 11, 28, 0, 0, 0, 0, DateTimeKind.Utc), 1, true, "Available", "Lost Person Group B - North Stand", 3 },
                    { 25, 2, new DateTime(2026, 12, 2, 0, 0, 0, 0, DateTimeKind.Utc), 2, true, "Available", "Medical Group B - Stage Front", 8 },
                    { 26, 1, new DateTime(2026, 12, 2, 0, 0, 0, 0, DateTimeKind.Utc), 2, true, "Available", "Security Group B - Food Stalls", 9 },
                    { 27, 3, new DateTime(2026, 12, 2, 0, 0, 0, 0, DateTimeKind.Utc), 2, true, "Available", "Cleaning Group B - Main Gate", 7 },
                    { 28, 4, new DateTime(2026, 12, 2, 0, 0, 0, 0, DateTimeKind.Utc), 2, true, "Available", "Lost Person Group B - First Aid", 10 },
                    { 29, 2, new DateTime(2026, 12, 2, 0, 0, 0, 0, DateTimeKind.Utc), 3, true, "Available", "Medical Group B - Hall A", 12 },
                    { 30, 1, new DateTime(2026, 12, 2, 0, 0, 0, 0, DateTimeKind.Utc), 3, true, "Available", "Security Group B - Hall B", 13 },
                    { 31, 3, new DateTime(2026, 12, 2, 0, 0, 0, 0, DateTimeKind.Utc), 3, true, "Available", "Cleaning Group B - Main Entrance", 11 },
                    { 32, 4, new DateTime(2026, 12, 2, 0, 0, 0, 0, DateTimeKind.Utc), 3, true, "Available", "Lost Person Group B - First Aid", 14 },
                    { 33, 2, new DateTime(2026, 12, 2, 0, 0, 0, 0, DateTimeKind.Utc), 4, true, "Available", "Medical Group B - KM 5 Water Station", 16 },
                    { 34, 1, new DateTime(2026, 12, 2, 0, 0, 0, 0, DateTimeKind.Utc), 4, true, "Available", "Security Group B - KM 10 Turn", 17 },
                    { 35, 3, new DateTime(2026, 12, 2, 0, 0, 0, 0, DateTimeKind.Utc), 4, true, "Available", "Cleaning Group B - Start Line", 15 },
                    { 36, 4, new DateTime(2026, 12, 2, 0, 0, 0, 0, DateTimeKind.Utc), 4, true, "Available", "Lost Person Group B - Medical Point", 18 },
                    { 37, 2, new DateTime(2026, 12, 2, 0, 0, 0, 0, DateTimeKind.Utc), 5, true, "Available", "Medical Group B - Food Lane", 20 },
                    { 38, 1, new DateTime(2026, 12, 2, 0, 0, 0, 0, DateTimeKind.Utc), 5, true, "Available", "Security Group B - Kids Area", 21 },
                    { 39, 3, new DateTime(2026, 12, 2, 0, 0, 0, 0, DateTimeKind.Utc), 5, true, "Available", "Cleaning Group B - Entrance", 19 },
                    { 40, 4, new DateTime(2026, 12, 2, 0, 0, 0, 0, DateTimeKind.Utc), 5, true, "Available", "Lost Person Group B - First Aid", 22 }
                });

            migrationBuilder.CreateIndex(
                name: "IX_TeamReviews_EventId_TeamId",
                table: "TeamReviews",
                columns: new[] { "EventId", "TeamId" });

            migrationBuilder.CreateIndex(
                name: "IX_TeamReviews_IncidentId",
                table: "TeamReviews",
                column: "IncidentId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_TeamReviews_ReviewerId",
                table: "TeamReviews",
                column: "ReviewerId");

            migrationBuilder.CreateIndex(
                name: "IX_TeamReviews_TeamId",
                table: "TeamReviews",
                column: "TeamId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "TeamReviews");

            migrationBuilder.DeleteData(
                table: "FieldTeams",
                keyColumn: "TeamId",
                keyValue: 21);

            migrationBuilder.DeleteData(
                table: "FieldTeams",
                keyColumn: "TeamId",
                keyValue: 22);

            migrationBuilder.DeleteData(
                table: "FieldTeams",
                keyColumn: "TeamId",
                keyValue: 23);

            migrationBuilder.DeleteData(
                table: "FieldTeams",
                keyColumn: "TeamId",
                keyValue: 24);

            migrationBuilder.DeleteData(
                table: "FieldTeams",
                keyColumn: "TeamId",
                keyValue: 25);

            migrationBuilder.DeleteData(
                table: "FieldTeams",
                keyColumn: "TeamId",
                keyValue: 26);

            migrationBuilder.DeleteData(
                table: "FieldTeams",
                keyColumn: "TeamId",
                keyValue: 27);

            migrationBuilder.DeleteData(
                table: "FieldTeams",
                keyColumn: "TeamId",
                keyValue: 28);

            migrationBuilder.DeleteData(
                table: "FieldTeams",
                keyColumn: "TeamId",
                keyValue: 29);

            migrationBuilder.DeleteData(
                table: "FieldTeams",
                keyColumn: "TeamId",
                keyValue: 30);

            migrationBuilder.DeleteData(
                table: "FieldTeams",
                keyColumn: "TeamId",
                keyValue: 31);

            migrationBuilder.DeleteData(
                table: "FieldTeams",
                keyColumn: "TeamId",
                keyValue: 32);

            migrationBuilder.DeleteData(
                table: "FieldTeams",
                keyColumn: "TeamId",
                keyValue: 33);

            migrationBuilder.DeleteData(
                table: "FieldTeams",
                keyColumn: "TeamId",
                keyValue: 34);

            migrationBuilder.DeleteData(
                table: "FieldTeams",
                keyColumn: "TeamId",
                keyValue: 35);

            migrationBuilder.DeleteData(
                table: "FieldTeams",
                keyColumn: "TeamId",
                keyValue: 36);

            migrationBuilder.DeleteData(
                table: "FieldTeams",
                keyColumn: "TeamId",
                keyValue: 37);

            migrationBuilder.DeleteData(
                table: "FieldTeams",
                keyColumn: "TeamId",
                keyValue: 38);

            migrationBuilder.DeleteData(
                table: "FieldTeams",
                keyColumn: "TeamId",
                keyValue: 39);

            migrationBuilder.DeleteData(
                table: "FieldTeams",
                keyColumn: "TeamId",
                keyValue: 40);

            migrationBuilder.DropColumn(
                name: "IsLivePhoto",
                table: "IncidentImages");

            migrationBuilder.DropColumn(
                name: "CheckIsReal",
                table: "Assignments");

            migrationBuilder.DropColumn(
                name: "Kind",
                table: "Assignments");

            migrationBuilder.UpdateData(
                table: "FieldTeams",
                keyColumn: "TeamId",
                keyValue: 1,
                column: "TeamName",
                value: "Medical Team A - Medical Tent");

            migrationBuilder.UpdateData(
                table: "FieldTeams",
                keyColumn: "TeamId",
                keyValue: 2,
                column: "TeamName",
                value: "Security Team A - Gate 1");

            migrationBuilder.UpdateData(
                table: "FieldTeams",
                keyColumn: "TeamId",
                keyValue: 3,
                column: "TeamName",
                value: "Cleaning Team A - Food Court");

            migrationBuilder.UpdateData(
                table: "FieldTeams",
                keyColumn: "TeamId",
                keyValue: 4,
                column: "TeamName",
                value: "Lost Person Team - Gate 5");

            migrationBuilder.UpdateData(
                table: "FieldTeams",
                keyColumn: "TeamId",
                keyValue: 5,
                column: "TeamName",
                value: "Medical Team - First Aid");

            migrationBuilder.UpdateData(
                table: "FieldTeams",
                keyColumn: "TeamId",
                keyValue: 6,
                column: "TeamName",
                value: "Security Team - Main Gate");

            migrationBuilder.UpdateData(
                table: "FieldTeams",
                keyColumn: "TeamId",
                keyValue: 7,
                column: "TeamName",
                value: "Cleaning Team - Food Stalls");

            migrationBuilder.UpdateData(
                table: "FieldTeams",
                keyColumn: "TeamId",
                keyValue: 8,
                column: "TeamName",
                value: "Lost Person Team - Stage Front");

            migrationBuilder.UpdateData(
                table: "FieldTeams",
                keyColumn: "TeamId",
                keyValue: 9,
                column: "TeamName",
                value: "Medical Team - First Aid");

            migrationBuilder.UpdateData(
                table: "FieldTeams",
                keyColumn: "TeamId",
                keyValue: 10,
                column: "TeamName",
                value: "Security Team - Main Entrance");

            migrationBuilder.UpdateData(
                table: "FieldTeams",
                keyColumn: "TeamId",
                keyValue: 11,
                column: "TeamName",
                value: "Cleaning Team - Hall B");

            migrationBuilder.UpdateData(
                table: "FieldTeams",
                keyColumn: "TeamId",
                keyValue: 12,
                column: "TeamName",
                value: "Lost Person Team - Hall A");

            migrationBuilder.UpdateData(
                table: "FieldTeams",
                keyColumn: "TeamId",
                keyValue: 13,
                column: "TeamName",
                value: "Medical Team - Medical Point");

            migrationBuilder.UpdateData(
                table: "FieldTeams",
                keyColumn: "TeamId",
                keyValue: 14,
                column: "TeamName",
                value: "Security Team - Start Line");

            migrationBuilder.UpdateData(
                table: "FieldTeams",
                keyColumn: "TeamId",
                keyValue: 15,
                column: "TeamName",
                value: "Cleaning Team - KM 10 Turn");

            migrationBuilder.UpdateData(
                table: "FieldTeams",
                keyColumn: "TeamId",
                keyValue: 16,
                column: "TeamName",
                value: "Lost Person Team - KM 5 Water Station");

            migrationBuilder.UpdateData(
                table: "FieldTeams",
                keyColumn: "TeamId",
                keyValue: 17,
                column: "TeamName",
                value: "Medical Team - First Aid");

            migrationBuilder.UpdateData(
                table: "FieldTeams",
                keyColumn: "TeamId",
                keyValue: 18,
                column: "TeamName",
                value: "Security Team - Entrance");

            migrationBuilder.UpdateData(
                table: "FieldTeams",
                keyColumn: "TeamId",
                keyValue: 19,
                column: "TeamName",
                value: "Cleaning Team - Kids Area");

            migrationBuilder.UpdateData(
                table: "FieldTeams",
                keyColumn: "TeamId",
                keyValue: 20,
                column: "TeamName",
                value: "Lost Person Team - Food Lane");
        }
    }
}
