using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PlacementTracker.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddStudentResume : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ResumePath",
                table: "Users",
                type: "nvarchar(300)",
                maxLength: 300,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ResumePath",
                table: "Users");
        }
    }
}
