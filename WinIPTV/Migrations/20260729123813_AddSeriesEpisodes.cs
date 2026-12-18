using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WinIPTV.Migrations
{
    /// <inheritdoc />
    public partial class AddSeriesEpisodes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "SeriesEpisodes",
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
                    Title = table.Column<string>(type: "TEXT", nullable: false),
                    ContainerExtension = table.Column<string>(type: "TEXT", nullable: false),
                    PosterUrl = table.Column<string>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SeriesEpisodes", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_SeriesEpisodes_IptvServiceAccountId_EpisodeId",
                table: "SeriesEpisodes",
                columns: new[] { "IptvServiceAccountId", "EpisodeId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SeriesEpisodes_IptvServiceAccountId_SeriesId",
                table: "SeriesEpisodes",
                columns: new[] { "IptvServiceAccountId", "SeriesId" });

            migrationBuilder.CreateIndex(
                name: "IX_SeriesEpisodes_IptvServiceAccountId_SeriesItemId_SeasonNumber_EpisodeNumber",
                table: "SeriesEpisodes",
                columns: new[] { "IptvServiceAccountId", "SeriesItemId", "SeasonNumber", "EpisodeNumber" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "SeriesEpisodes");
        }
    }
}
