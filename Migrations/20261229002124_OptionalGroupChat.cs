using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WichtelApp.Migrations
{
    /// <inheritdoc />
    public partial class OptionalGroupChat : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "ChatEnabled",
                table: "Groups",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            // Bestehende Gruppen behalten ihren bisherigen Chat-Zugriff.
            migrationBuilder.Sql("""UPDATE "Groups" SET "ChatEnabled" = TRUE;""");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ChatEnabled",
                table: "Groups");
        }
    }
}
