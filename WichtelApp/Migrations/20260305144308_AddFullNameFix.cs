using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WichtelApp.Migrations
{
    /// <inheritdoc />
    public partial class AddFullNameFix : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "Id",
                table: "Groups",
                newName: "GroupId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "GroupId",
                table: "Groups",
                newName: "Id");
        }
    }
}
