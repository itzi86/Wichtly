using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WichtelApp.Migrations
{
    /// <inheritdoc />
    public partial class TrackViewedWishes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "LastViewedWishId",
                table: "DrawResults",
                type: "integer",
                nullable: false,
                defaultValue: 0);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "LastViewedWishId",
                table: "DrawResults");
        }
    }
}
