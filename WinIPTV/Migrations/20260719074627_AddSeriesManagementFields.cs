using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WinIPTV.Migrations
{
    /// <inheritdoc />
    public partial class AddSeriesManagementFields : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Cover",
                table: "SeriesItems",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsViewed",
                table: "SeriesItems",
                type: "INTEGER",
                nullable: false,
                defaultValue: false);

            migrationBuilder.CreateIndex(
                name: "IX_SeriesItems_IptvServiceAccountId_CategoryId",
                table: "SeriesItems",
                columns: new[] { "IptvServiceAccountId", "CategoryId" });

            migrationBuilder.CreateIndex(
                name: "IX_SeriesItems_IptvServiceAccountId_IsFavorite",
                table: "SeriesItems",
                columns: new[] { "IptvServiceAccountId", "IsFavorite" });

            migrationBuilder.CreateIndex(
                name: "IX_SeriesItems_IptvServiceAccountId_IsViewed",
                table: "SeriesItems",
                columns: new[] { "IptvServiceAccountId", "IsViewed" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_SeriesItems_IptvServiceAccountId_CategoryId",
                table: "SeriesItems");

            migrationBuilder.DropIndex(
                name: "IX_SeriesItems_IptvServiceAccountId_IsFavorite",
                table: "SeriesItems");

            migrationBuilder.DropIndex(
                name: "IX_SeriesItems_IptvServiceAccountId_IsViewed",
                table: "SeriesItems");

            migrationBuilder.DropColumn(
                name: "Cover",
                table: "SeriesItems");

            migrationBuilder.DropColumn(
                name: "IsViewed",
                table: "SeriesItems");
        }
    }
}
