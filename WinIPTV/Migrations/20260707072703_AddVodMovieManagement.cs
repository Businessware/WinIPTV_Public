using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WinIPTV.Migrations
{
    /// <inheritdoc />
    public partial class AddVodMovieManagement : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<double>(
                name: "DurationSeconds",
                table: "VodStreams",
                type: "REAL",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsViewed",
                table: "VodStreams",
                type: "INTEGER",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<DateTime>(
                name: "LastWatchedAtUtc",
                table: "VodStreams",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ReleaseYear",
                table: "VodStreams",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<double>(
                name: "ResumePositionSeconds",
                table: "VodStreams",
                type: "REAL",
                nullable: false,
                defaultValue: 0.0);

            migrationBuilder.AddColumn<string>(
                name: "StreamIcon",
                table: "VodStreams",
                type: "TEXT",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_VodStreams_IptvServiceAccountId_CategoryId",
                table: "VodStreams",
                columns: new[] { "IptvServiceAccountId", "CategoryId" });

            migrationBuilder.CreateIndex(
                name: "IX_VodStreams_IptvServiceAccountId_IsFavorite",
                table: "VodStreams",
                columns: new[] { "IptvServiceAccountId", "IsFavorite" });

            migrationBuilder.CreateIndex(
                name: "IX_VodStreams_IptvServiceAccountId_IsViewed",
                table: "VodStreams",
                columns: new[] { "IptvServiceAccountId", "IsViewed" });

            migrationBuilder.CreateIndex(
                name: "IX_VodStreams_IptvServiceAccountId_LastWatchedAtUtc",
                table: "VodStreams",
                columns: new[] { "IptvServiceAccountId", "LastWatchedAtUtc" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_VodStreams_IptvServiceAccountId_CategoryId",
                table: "VodStreams");

            migrationBuilder.DropIndex(
                name: "IX_VodStreams_IptvServiceAccountId_IsFavorite",
                table: "VodStreams");

            migrationBuilder.DropIndex(
                name: "IX_VodStreams_IptvServiceAccountId_IsViewed",
                table: "VodStreams");

            migrationBuilder.DropIndex(
                name: "IX_VodStreams_IptvServiceAccountId_LastWatchedAtUtc",
                table: "VodStreams");

            migrationBuilder.DropColumn(
                name: "DurationSeconds",
                table: "VodStreams");

            migrationBuilder.DropColumn(
                name: "IsViewed",
                table: "VodStreams");

            migrationBuilder.DropColumn(
                name: "LastWatchedAtUtc",
                table: "VodStreams");

            migrationBuilder.DropColumn(
                name: "ReleaseYear",
                table: "VodStreams");

            migrationBuilder.DropColumn(
                name: "ResumePositionSeconds",
                table: "VodStreams");

            migrationBuilder.DropColumn(
                name: "StreamIcon",
                table: "VodStreams");
        }
    }
}
