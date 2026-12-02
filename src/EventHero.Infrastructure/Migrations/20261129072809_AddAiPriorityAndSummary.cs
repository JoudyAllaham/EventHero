using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EventHero.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddAiPriorityAndSummary : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "SuggestedPriority",
                table: "AIAnalyses",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Summary",
                table: "AIAnalyses",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "SuggestedPriority",
                table: "AIAnalyses");

            migrationBuilder.DropColumn(
                name: "Summary",
                table: "AIAnalyses");
        }
    }
}
