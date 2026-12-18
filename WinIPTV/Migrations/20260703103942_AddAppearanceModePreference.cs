using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WinIPTV.Migrations
{
    /// <inheritdoc />
    public partial class AddAppearanceModePreference : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "AppearanceMode",
                table: "Preferences",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.Sql(
                "UPDATE Preferences SET AppearanceMode = CASE WHEN DarkTheme THEN 2 ELSE 1 END;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "AppearanceMode",
                table: "Preferences");
        }
    }
}
