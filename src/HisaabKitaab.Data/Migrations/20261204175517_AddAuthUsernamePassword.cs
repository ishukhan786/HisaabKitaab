using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HisaabKitaab.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddAuthUsernamePassword : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsPasswordEnabled",
                table: "AppSettings",
                type: "INTEGER",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "PasswordHash",
                table: "AppSettings",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PasswordSalt",
                table: "AppSettings",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Username",
                table: "AppSettings",
                type: "TEXT",
                nullable: true);

            migrationBuilder.UpdateData(
                table: "AppSettings",
                keyColumn: "Id",
                keyValue: 1,
                columns: new[] { "IsPasswordEnabled", "PasswordHash", "PasswordSalt", "Username" },
                values: new object[] { false, null, null, null });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "IsPasswordEnabled",
                table: "AppSettings");

            migrationBuilder.DropColumn(
                name: "PasswordHash",
                table: "AppSettings");

            migrationBuilder.DropColumn(
                name: "PasswordSalt",
                table: "AppSettings");

            migrationBuilder.DropColumn(
                name: "Username",
                table: "AppSettings");
        }
    }
}
