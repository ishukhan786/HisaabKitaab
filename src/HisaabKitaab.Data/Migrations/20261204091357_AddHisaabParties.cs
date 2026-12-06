using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HisaabKitaab.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddHisaabParties : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "PartyId",
                table: "HisaabRegisterEntries",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "HisaabParties",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Name = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false),
                    Currency = table.Column<string>(type: "TEXT", maxLength: 40, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "TEXT", nullable: true),
                    IsDeleted = table.Column<bool>(type: "INTEGER", nullable: false),
                    DeletedAt = table.Column<DateTime>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_HisaabParties", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_HisaabRegisterEntries_PartyId",
                table: "HisaabRegisterEntries",
                column: "PartyId");

            migrationBuilder.CreateIndex(
                name: "IX_HisaabParties_Name",
                table: "HisaabParties",
                column: "Name");

            migrationBuilder.AddForeignKey(
                name: "FK_HisaabRegisterEntries_HisaabParties_PartyId",
                table: "HisaabRegisterEntries",
                column: "PartyId",
                principalTable: "HisaabParties",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_HisaabRegisterEntries_HisaabParties_PartyId",
                table: "HisaabRegisterEntries");

            migrationBuilder.DropTable(
                name: "HisaabParties");

            migrationBuilder.DropIndex(
                name: "IX_HisaabRegisterEntries_PartyId",
                table: "HisaabRegisterEntries");

            migrationBuilder.DropColumn(
                name: "PartyId",
                table: "HisaabRegisterEntries");
        }
    }
}
