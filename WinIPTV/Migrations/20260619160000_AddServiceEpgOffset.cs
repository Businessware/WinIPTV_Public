using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using WinIPTV.Domain;

#nullable disable

namespace WinIPTV.Migrations
{
    [DbContext(typeof(AppDbContext))]
    [Migration("20260619160000_AddServiceEpgOffset")]
    public partial class AddServiceEpgOffset : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "EpgOffsetMinutes",
                table: "IptvServiceAccounts",
                type: "INTEGER",
                nullable: false,
                defaultValue: -60);

            migrationBuilder.Sql("""
                UPDATE IptvServiceAccounts
                SET EpgOffsetMinutes = COALESCE(
                    (SELECT EpgOffsetMinutes FROM Preferences ORDER BY Id LIMIT 1),
                    -60);
                """);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "EpgOffsetMinutes",
                table: "IptvServiceAccounts");
        }
    }
}
