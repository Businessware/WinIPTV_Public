using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WinIPTV.Migrations
{
    /// <inheritdoc />
    public partial class Update_StreamCategory : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "StreamCount",
                table: "VodCategories",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "StreamCount",
                table: "SeriesCategories",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "StreamCount",
                table: "LiveCategories",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "StreamCount",
                table: "VodCategories");

            migrationBuilder.DropColumn(
                name: "StreamCount",
                table: "SeriesCategories");

            migrationBuilder.DropColumn(
                name: "StreamCount",
                table: "LiveCategories");
        }
    }
}
