using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HisaabKitaab.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddPartyStartingSerialNo : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "StartingSerialNo",
                table: "HisaabParties",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "StartingSerialNo",
                table: "HisaabParties");
        }
    }
}
