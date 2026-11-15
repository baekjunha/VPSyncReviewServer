using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace VPSyncReviewServer.Migrations
{
    /// <inheritdoc />
    public partial class AddScreenshotFileName : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ScreenshotFileName",
                table: "Reviews",
                type: "nvarchar(max)",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ScreenshotFileName",
                table: "Reviews");
        }
    }
}
