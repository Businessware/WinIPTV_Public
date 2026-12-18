using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WinIPTV.Migrations
{
    /// <inheritdoc />
    public partial class AddMainWindowPlacementPreferences : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "MainWindowHeight",
                table: "Preferences",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "MainWindowLeft",
                table: "Preferences",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "MainWindowMaximized",
                table: "Preferences",
                type: "INTEGER",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<int>(
                name: "MainWindowTop",
                table: "Preferences",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "MainWindowWidth",
                table: "Preferences",
                type: "INTEGER",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "MainWindowHeight",
                table: "Preferences");

            migrationBuilder.DropColumn(
                name: "MainWindowLeft",
                table: "Preferences");

            migrationBuilder.DropColumn(
                name: "MainWindowMaximized",
                table: "Preferences");

            migrationBuilder.DropColumn(
                name: "MainWindowTop",
                table: "Preferences");

            migrationBuilder.DropColumn(
                name: "MainWindowWidth",
                table: "Preferences");
        }
    }
}
