using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PlacementTracker.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddOpeningIsClosed : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsClosed",
                table: "Openings",
                type: "bit",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "IsClosed",
                table: "Openings");
        }
    }
}
