using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PlacementTracker.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddApplicationStatusHistory : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ApplicationStatusHistory",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    JobApplicationId = table.Column<int>(type: "int", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    ChangedOn = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ApplicationStatusHistory", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ApplicationStatusHistory_JobApplications_JobApplicationId",
                        column: x => x.JobApplicationId,
                        principalTable: "JobApplications",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ApplicationStatusHistory_JobApplicationId",
                table: "ApplicationStatusHistory",
                column: "JobApplicationId");

            // Give existing applications a starting timeline.
            // Every application gets an "Applied" step, and non-Applied rows
            // also get their current status so the history is not empty.
            migrationBuilder.Sql(
                "INSERT INTO [ApplicationStatusHistory] ([JobApplicationId], [Status], [ChangedOn]) " +
                "SELECT [Id], N'Applied', [AppliedOn] FROM [JobApplications];");

            migrationBuilder.Sql(
                "INSERT INTO [ApplicationStatusHistory] ([JobApplicationId], [Status], [ChangedOn]) " +
                "SELECT [Id], [Status], [AppliedOn] FROM [JobApplications] WHERE [Status] <> N'Applied';");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ApplicationStatusHistory");
        }
    }
}
