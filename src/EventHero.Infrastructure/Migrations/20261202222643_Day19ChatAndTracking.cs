using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EventHero.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class Day19ChatAndTracking : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<double>(
                name: "TeamLatitude",
                table: "Assignments",
                type: "float",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "TeamLocationAt",
                table: "Assignments",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<double>(
                name: "TeamLongitude",
                table: "Assignments",
                type: "float",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "ReportMessages",
                columns: table => new
                {
                    MessageId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    IncidentId = table.Column<int>(type: "int", nullable: false),
                    UserId = table.Column<int>(type: "int", nullable: false),
                    Text = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ReportMessages", x => x.MessageId);
                    table.ForeignKey(
                        name: "FK_ReportMessages_Incidents_IncidentId",
                        column: x => x.IncidentId,
                        principalTable: "Incidents",
                        principalColumn: "IncidentId",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ReportMessages_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "UserId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ReportMessages_IncidentId_CreatedAt",
                table: "ReportMessages",
                columns: new[] { "IncidentId", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_ReportMessages_UserId",
                table: "ReportMessages",
                column: "UserId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ReportMessages");

            migrationBuilder.DropColumn(
                name: "TeamLatitude",
                table: "Assignments");

            migrationBuilder.DropColumn(
                name: "TeamLocationAt",
                table: "Assignments");

            migrationBuilder.DropColumn(
                name: "TeamLongitude",
                table: "Assignments");
        }
    }
}
