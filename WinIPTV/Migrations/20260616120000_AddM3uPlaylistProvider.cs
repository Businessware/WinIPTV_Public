using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using WinIPTV.Domain;

#nullable disable

namespace WinIPTV.Migrations
{
    /// <inheritdoc />
    [DbContext(typeof(AppDbContext))]
    [Migration("20260616120000_AddM3uPlaylistProvider")]
    public partial class AddM3uPlaylistProvider : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "EpgSourceUrl",
                table: "IptvServiceAccounts",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ServiceType",
                table: "IptvServiceAccounts",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "AspectRatio",
                table: "LiveStreams",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "AudioTrack",
                table: "LiveStreams",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Catchup",
                table: "LiveStreams",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "CatchupDays",
                table: "LiveStreams",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "CatchupSource",
                table: "LiveStreams",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "GroupTitle",
                table: "LiveStreams",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ParentCode",
                table: "LiveStreams",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Radio",
                table: "LiveStreams",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "RawM3uAttributes",
                table: "LiveStreams",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Timeshift",
                table: "LiveStreams",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "TvgName",
                table: "LiveStreams",
                type: "TEXT",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "EpgSourceUrl",
                table: "IptvServiceAccounts");

            migrationBuilder.DropColumn(
                name: "ServiceType",
                table: "IptvServiceAccounts");

            migrationBuilder.DropColumn(
                name: "AspectRatio",
                table: "LiveStreams");

            migrationBuilder.DropColumn(
                name: "AudioTrack",
                table: "LiveStreams");

            migrationBuilder.DropColumn(
                name: "Catchup",
                table: "LiveStreams");

            migrationBuilder.DropColumn(
                name: "CatchupDays",
                table: "LiveStreams");

            migrationBuilder.DropColumn(
                name: "CatchupSource",
                table: "LiveStreams");

            migrationBuilder.DropColumn(
                name: "GroupTitle",
                table: "LiveStreams");

            migrationBuilder.DropColumn(
                name: "ParentCode",
                table: "LiveStreams");

            migrationBuilder.DropColumn(
                name: "Radio",
                table: "LiveStreams");

            migrationBuilder.DropColumn(
                name: "RawM3uAttributes",
                table: "LiveStreams");

            migrationBuilder.DropColumn(
                name: "Timeshift",
                table: "LiveStreams");

            migrationBuilder.DropColumn(
                name: "TvgName",
                table: "LiveStreams");
        }
    }
}
