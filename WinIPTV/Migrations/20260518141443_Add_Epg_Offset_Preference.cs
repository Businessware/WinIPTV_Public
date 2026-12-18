using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WinIPTV.Migrations
{
    /// <inheritdoc />
    public partial class Add_Epg_Offset_Preference : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "EpgOffsetMinutes",
                table: "Preferences",
                type: "INTEGER",
                nullable: false,
                defaultValue: -60);

            migrationBuilder.Sql("DELETE FROM EpgPrograms;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "EpgOffsetMinutes",
                table: "Preferences");
        }
    }
}
