using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EventHero.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddLostChildrenWeatherDuplicates : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ImageUrl",
                table: "Notifications",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "DuplicateOfIncidentId",
                table: "Incidents",
                type: "int",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "LostChildren",
                columns: table => new
                {
                    IncidentId = table.Column<int>(type: "int", nullable: false),
                    ChildName = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: false),
                    Age = table.Column<int>(type: "int", nullable: false),
                    Clothes = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    LastSeenZoneId = table.Column<int>(type: "int", nullable: true),
                    PhotoImageId = table.Column<int>(type: "int", nullable: true),
                    IsFound = table.Column<bool>(type: "bit", nullable: false),
                    FoundAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    FoundById = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LostChildren", x => x.IncidentId);
                    table.ForeignKey(
                        name: "FK_LostChildren_Incidents_IncidentId",
                        column: x => x.IncidentId,
                        principalTable: "Incidents",
                        principalColumn: "IncidentId",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_LostChildren_Zones_LastSeenZoneId",
                        column: x => x.LastSeenZoneId,
                        principalTable: "Zones",
                        principalColumn: "ZoneId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "WeatherReadings",
                columns: table => new
                {
                    ReadingId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    EventId = table.Column<int>(type: "int", nullable: false),
                    TemperatureC = table.Column<double>(type: "float", nullable: false),
                    FeelsLikeC = table.Column<double>(type: "float", nullable: false),
                    HumidityPercent = table.Column<int>(type: "int", nullable: false),
                    IsHeatAlert = table.Column<bool>(type: "bit", nullable: false),
                    CheckedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WeatherReadings", x => x.ReadingId);
                    table.ForeignKey(
                        name: "FK_WeatherReadings_Events_EventId",
                        column: x => x.EventId,
                        principalTable: "Events",
                        principalColumn: "EventId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Incidents_DuplicateOfIncidentId",
                table: "Incidents",
                column: "DuplicateOfIncidentId");

            migrationBuilder.CreateIndex(
                name: "IX_LostChildren_IsFound",
                table: "LostChildren",
                column: "IsFound");

            migrationBuilder.CreateIndex(
                name: "IX_LostChildren_LastSeenZoneId",
                table: "LostChildren",
                column: "LastSeenZoneId");

            migrationBuilder.CreateIndex(
                name: "IX_WeatherReadings_EventId_CheckedAt",
                table: "WeatherReadings",
                columns: new[] { "EventId", "CheckedAt" });

            migrationBuilder.AddForeignKey(
                name: "FK_Incidents_Incidents_DuplicateOfIncidentId",
                table: "Incidents",
                column: "DuplicateOfIncidentId",
                principalTable: "Incidents",
                principalColumn: "IncidentId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Incidents_Incidents_DuplicateOfIncidentId",
                table: "Incidents");

            migrationBuilder.DropTable(
                name: "LostChildren");

            migrationBuilder.DropTable(
                name: "WeatherReadings");

            migrationBuilder.DropIndex(
                name: "IX_Incidents_DuplicateOfIncidentId",
                table: "Incidents");

            migrationBuilder.DropColumn(
                name: "ImageUrl",
                table: "Notifications");

            migrationBuilder.DropColumn(
                name: "DuplicateOfIncidentId",
                table: "Incidents");
        }
    }
}
