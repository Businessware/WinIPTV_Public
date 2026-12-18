using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WinIPTV.Migrations
{
    /// <inheritdoc />
    public partial class Add_Live_History : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "LastPlayedAt",
                table: "LiveStreams",
                type: "TEXT",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_LiveStreams_LastPlayedAt",
                table: "LiveStreams",
                column: "LastPlayedAt");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_LiveStreams_LastPlayedAt",
                table: "LiveStreams");

            migrationBuilder.DropColumn(
                name: "LastPlayedAt",
                table: "LiveStreams");
        }
    }
}
