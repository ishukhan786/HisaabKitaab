using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HisaabKitaab.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddPrintFontSize : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<double>(
                name: "PrintFontSize",
                table: "AppSettings",
                type: "REAL",
                nullable: false,
                defaultValue: 0.0);

            migrationBuilder.UpdateData(
                table: "AppSettings",
                keyColumn: "Id",
                keyValue: 1,
                column: "PrintFontSize",
                value: 11.0);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "PrintFontSize",
                table: "AppSettings");
        }
    }
}
