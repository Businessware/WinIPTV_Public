using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WinIPTV.Migrations
{
    /// <inheritdoc />
    public partial class AddIptvServiceAccounts : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_EpgPrograms_ChannelId",
                table: "EpgPrograms");

            migrationBuilder.DropIndex(
                name: "IX_EpgPrograms_ChannelId_StartUtc_EndUtc",
                table: "EpgPrograms");

            migrationBuilder.DropIndex(
                name: "IX_EpgPrograms_StreamId",
                table: "EpgPrograms");

            migrationBuilder.DropIndex(
                name: "IX_EpgPrograms_StreamId_StartUtc_EndUtc",
                table: "EpgPrograms");

            migrationBuilder.DropIndex(
                name: "IX_EpgChannels_ChannelId",
                table: "EpgChannels");

            migrationBuilder.AddColumn<int>(
                name: "IptvServiceAccountId",
                table: "VodStreams",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "IptvServiceAccountId",
                table: "VodCategories",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "IptvServiceAccountId",
                table: "SeriesItems",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "IptvServiceAccountId",
                table: "SeriesCategories",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "IptvServiceAccountId",
                table: "LiveStreams",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "IptvServiceAccountId",
                table: "LiveCategories",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "IptvServiceAccountId",
                table: "EpgPrograms",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "IptvServiceAccountId",
                table: "EpgChannels",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateTable(
                name: "IptvServiceAccounts",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    FriendlyName = table.Column<string>(type: "TEXT", nullable: false),
                    Username = table.Column<string>(type: "TEXT", nullable: false),
                    Password = table.Column<string>(type: "TEXT", nullable: false),
                    ServiceUrl = table.Column<string>(type: "TEXT", nullable: false),
                    IsActive = table.Column<bool>(type: "INTEGER", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                    LastAuthenticatedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: true),
                    LastLiveRefresh = table.Column<DateTime>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_IptvServiceAccounts", x => x.Id);
                });

            migrationBuilder.Sql(
                """
                INSERT INTO IptvServiceAccounts
                    (Id, FriendlyName, Username, Password, ServiceUrl, IsActive, CreatedAtUtc)
                SELECT
                    Id,
                    FriendlyName,
                    Username,
                    Password,
                    ServiceUrl,
                    CASE WHEN Id = (SELECT MIN(Id) FROM Users) THEN 1 ELSE 0 END,
                    strftime('%Y-%m-%d %H:%M:%f', 'now')
                FROM Users;
                """);

            migrationBuilder.Sql(
                """
                UPDATE LiveCategories
                SET IptvServiceAccountId = COALESCE(
                    (SELECT Id FROM IptvServiceAccounts WHERE IsActive = 1 LIMIT 1),
                    0);

                UPDATE LiveStreams
                SET IptvServiceAccountId = COALESCE(
                    (SELECT Id FROM IptvServiceAccounts WHERE IsActive = 1 LIMIT 1),
                    0);

                UPDATE VodCategories
                SET IptvServiceAccountId = COALESCE(
                    (SELECT Id FROM IptvServiceAccounts WHERE IsActive = 1 LIMIT 1),
                    0);

                UPDATE VodStreams
                SET IptvServiceAccountId = COALESCE(
                    (SELECT Id FROM IptvServiceAccounts WHERE IsActive = 1 LIMIT 1),
                    0);

                UPDATE SeriesCategories
                SET IptvServiceAccountId = COALESCE(
                    (SELECT Id FROM IptvServiceAccounts WHERE IsActive = 1 LIMIT 1),
                    0);

                UPDATE SeriesItems
                SET IptvServiceAccountId = COALESCE(
                    (SELECT Id FROM IptvServiceAccounts WHERE IsActive = 1 LIMIT 1),
                    0);

                UPDATE EpgChannels
                SET IptvServiceAccountId = COALESCE(
                    (SELECT Id FROM IptvServiceAccounts WHERE IsActive = 1 LIMIT 1),
                    0);

                UPDATE EpgPrograms
                SET IptvServiceAccountId = COALESCE(
                    (SELECT Id FROM IptvServiceAccounts WHERE IsActive = 1 LIMIT 1),
                    0);
                """);

            migrationBuilder.DropTable(
                name: "Users");

            migrationBuilder.CreateIndex(
                name: "IX_VodStreams_IptvServiceAccountId_StreamId",
                table: "VodStreams",
                columns: new[] { "IptvServiceAccountId", "StreamId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_VodCategories_IptvServiceAccountId_CategoryId",
                table: "VodCategories",
                columns: new[] { "IptvServiceAccountId", "CategoryId" });

            migrationBuilder.CreateIndex(
                name: "IX_SeriesItems_IptvServiceAccountId_SeriesId",
                table: "SeriesItems",
                columns: new[] { "IptvServiceAccountId", "SeriesId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SeriesCategories_IptvServiceAccountId_CategoryId",
                table: "SeriesCategories",
                columns: new[] { "IptvServiceAccountId", "CategoryId" });

            migrationBuilder.CreateIndex(
                name: "IX_LiveStreams_IptvServiceAccountId_StreamId",
                table: "LiveStreams",
                columns: new[] { "IptvServiceAccountId", "StreamId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_LiveCategories_IptvServiceAccountId_CategoryId",
                table: "LiveCategories",
                columns: new[] { "IptvServiceAccountId", "CategoryId" });

            migrationBuilder.CreateIndex(
                name: "IX_EpgPrograms_IptvServiceAccountId_ChannelId",
                table: "EpgPrograms",
                columns: new[] { "IptvServiceAccountId", "ChannelId" });

            migrationBuilder.CreateIndex(
                name: "IX_EpgPrograms_IptvServiceAccountId_ChannelId_StartUtc_EndUtc",
                table: "EpgPrograms",
                columns: new[] { "IptvServiceAccountId", "ChannelId", "StartUtc", "EndUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_EpgPrograms_IptvServiceAccountId_StreamId",
                table: "EpgPrograms",
                columns: new[] { "IptvServiceAccountId", "StreamId" });

            migrationBuilder.CreateIndex(
                name: "IX_EpgPrograms_IptvServiceAccountId_StreamId_StartUtc_EndUtc",
                table: "EpgPrograms",
                columns: new[] { "IptvServiceAccountId", "StreamId", "StartUtc", "EndUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_EpgChannels_IptvServiceAccountId_ChannelId",
                table: "EpgChannels",
                columns: new[] { "IptvServiceAccountId", "ChannelId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_IptvServiceAccounts_IsActive",
                table: "IptvServiceAccounts",
                column: "IsActive");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_VodStreams_IptvServiceAccountId_StreamId",
                table: "VodStreams");

            migrationBuilder.DropIndex(
                name: "IX_VodCategories_IptvServiceAccountId_CategoryId",
                table: "VodCategories");

            migrationBuilder.DropIndex(
                name: "IX_SeriesItems_IptvServiceAccountId_SeriesId",
                table: "SeriesItems");

            migrationBuilder.DropIndex(
                name: "IX_SeriesCategories_IptvServiceAccountId_CategoryId",
                table: "SeriesCategories");

            migrationBuilder.DropIndex(
                name: "IX_LiveStreams_IptvServiceAccountId_StreamId",
                table: "LiveStreams");

            migrationBuilder.DropIndex(
                name: "IX_LiveCategories_IptvServiceAccountId_CategoryId",
                table: "LiveCategories");

            migrationBuilder.DropIndex(
                name: "IX_EpgPrograms_IptvServiceAccountId_ChannelId",
                table: "EpgPrograms");

            migrationBuilder.DropIndex(
                name: "IX_EpgPrograms_IptvServiceAccountId_ChannelId_StartUtc_EndUtc",
                table: "EpgPrograms");

            migrationBuilder.DropIndex(
                name: "IX_EpgPrograms_IptvServiceAccountId_StreamId",
                table: "EpgPrograms");

            migrationBuilder.DropIndex(
                name: "IX_EpgPrograms_IptvServiceAccountId_StreamId_StartUtc_EndUtc",
                table: "EpgPrograms");

            migrationBuilder.DropIndex(
                name: "IX_EpgChannels_IptvServiceAccountId_ChannelId",
                table: "EpgChannels");

            migrationBuilder.DropColumn(
                name: "IptvServiceAccountId",
                table: "VodStreams");

            migrationBuilder.DropColumn(
                name: "IptvServiceAccountId",
                table: "VodCategories");

            migrationBuilder.DropColumn(
                name: "IptvServiceAccountId",
                table: "SeriesItems");

            migrationBuilder.DropColumn(
                name: "IptvServiceAccountId",
                table: "SeriesCategories");

            migrationBuilder.DropColumn(
                name: "IptvServiceAccountId",
                table: "LiveStreams");

            migrationBuilder.DropColumn(
                name: "IptvServiceAccountId",
                table: "LiveCategories");

            migrationBuilder.DropColumn(
                name: "IptvServiceAccountId",
                table: "EpgPrograms");

            migrationBuilder.DropColumn(
                name: "IptvServiceAccountId",
                table: "EpgChannels");

            migrationBuilder.CreateTable(
                name: "Users",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    FriendlyName = table.Column<string>(type: "TEXT", nullable: false),
                    Password = table.Column<string>(type: "TEXT", nullable: false),
                    ServiceUrl = table.Column<string>(type: "TEXT", nullable: false),
                    Username = table.Column<string>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Users", x => x.Id);
                });

            migrationBuilder.Sql(
                """
                INSERT INTO Users
                    (Id, FriendlyName, Username, Password, ServiceUrl)
                SELECT
                    Id,
                    FriendlyName,
                    Username,
                    Password,
                    ServiceUrl
                FROM IptvServiceAccounts;
                """);

            migrationBuilder.DropTable(
                name: "IptvServiceAccounts");

            migrationBuilder.CreateIndex(
                name: "IX_EpgPrograms_ChannelId",
                table: "EpgPrograms",
                column: "ChannelId");

            migrationBuilder.CreateIndex(
                name: "IX_EpgPrograms_ChannelId_StartUtc_EndUtc",
                table: "EpgPrograms",
                columns: new[] { "ChannelId", "StartUtc", "EndUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_EpgPrograms_StreamId",
                table: "EpgPrograms",
                column: "StreamId");

            migrationBuilder.CreateIndex(
                name: "IX_EpgPrograms_StreamId_StartUtc_EndUtc",
                table: "EpgPrograms",
                columns: new[] { "StreamId", "StartUtc", "EndUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_EpgChannels_ChannelId",
                table: "EpgChannels",
                column: "ChannelId",
                unique: true);
        }
    }
}
