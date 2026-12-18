using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WinIPTV.Migrations
{
    /// <inheritdoc />
    public partial class AddSeriesEpisodeProgress : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "SeriesEpisodeProgress",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    IptvServiceAccountId = table.Column<int>(type: "INTEGER", nullable: false),
                    SeriesItemId = table.Column<int>(type: "INTEGER", nullable: false),
                    SeriesId = table.Column<int>(type: "INTEGER", nullable: false),
                    SeasonNumber = table.Column<int>(type: "INTEGER", nullable: false),
                    EpisodeNumber = table.Column<int>(type: "INTEGER", nullable: false),
                    EpisodeId = table.Column<string>(type: "TEXT", nullable: false),
                    EpisodeTitle = table.Column<string>(type: "TEXT", nullable: false),
                    IsViewed = table.Column<bool>(type: "INTEGER", nullable: false),
                    ResumePositionSeconds = table.Column<double>(type: "REAL", nullable: false),
                    DurationSeconds = table.Column<double>(type: "REAL", nullable: true),
                    LastWatchedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SeriesEpisodeProgress", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_SeriesEpisodeProgress_IptvServiceAccountId_SeriesId",
                table: "SeriesEpisodeProgress",
                columns: new[] { "IptvServiceAccountId", "SeriesId" });

            migrationBuilder.CreateIndex(
                name: "IX_SeriesEpisodeProgress_IptvServiceAccountId_SeriesItemId_IsViewed",
                table: "SeriesEpisodeProgress",
                columns: new[] { "IptvServiceAccountId", "SeriesItemId", "IsViewed" });

            migrationBuilder.CreateIndex(
                name: "IX_SeriesEpisodeProgress_IptvServiceAccountId_SeriesItemId_LastWatchedAtUtc",
                table: "SeriesEpisodeProgress",
                columns: new[] { "IptvServiceAccountId", "SeriesItemId", "LastWatchedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_SeriesEpisodeProgress_IptvServiceAccountId_SeriesItemId_SeasonNumber_EpisodeNumber",
                table: "SeriesEpisodeProgress",
                columns: new[] { "IptvServiceAccountId", "SeriesItemId", "SeasonNumber", "EpisodeNumber" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "SeriesEpisodeProgress");
        }
    }
}
