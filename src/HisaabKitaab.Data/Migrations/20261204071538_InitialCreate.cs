using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HisaabKitaab.Data.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "AccountSequences",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    LastNumber = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AccountSequences", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "AppSettings",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    BusinessName = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false),
                    LogoPath = table.Column<string>(type: "TEXT", nullable: true),
                    PrimaryCurrencyLabel = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    SecondaryCurrencyLabel = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    LanguageCode = table.Column<string>(type: "TEXT", maxLength: 16, nullable: false),
                    UseUrduNumerals = table.Column<bool>(type: "INTEGER", nullable: false),
                    ThemeMode = table.Column<string>(type: "TEXT", maxLength: 16, nullable: false),
                    BaqayaFormula = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false),
                    DefaultExchangeRate = table.Column<decimal>(type: "TEXT", precision: 18, scale: 4, nullable: false),
                    BackupFolderPath = table.Column<string>(type: "TEXT", nullable: true),
                    AutoBackupOnExit = table.Column<bool>(type: "INTEGER", nullable: false),
                    IsPinEnabled = table.Column<bool>(type: "INTEGER", nullable: false),
                    PinHash = table.Column<string>(type: "TEXT", nullable: true),
                    PinSalt = table.Column<string>(type: "TEXT", nullable: true),
                    PrintFooterNote = table.Column<string>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AppSettings", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ChangeLogs",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    EntityName = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                    EntityId = table.Column<int>(type: "INTEGER", nullable: false),
                    Action = table.Column<string>(type: "TEXT", maxLength: 50, nullable: false),
                    Summary = table.Column<string>(type: "TEXT", maxLength: 1000, nullable: false),
                    ChangedAt = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ChangeLogs", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Customers",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    AccountNumber = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    Name = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false),
                    Phone = table.Column<string>(type: "TEXT", maxLength: 50, nullable: true),
                    Address = table.Column<string>(type: "TEXT", maxLength: 500, nullable: true),
                    CurrentBalance = table.Column<decimal>(type: "TEXT", precision: 18, scale: 2, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "TEXT", nullable: true),
                    IsDeleted = table.Column<bool>(type: "INTEGER", nullable: false),
                    DeletedAt = table.Column<DateTime>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Customers", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "HisaabRegisterEntries",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    SerialNo = table.Column<int>(type: "INTEGER", nullable: false),
                    Date = table.Column<DateTime>(type: "TEXT", nullable: false),
                    Sender = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false),
                    Receiver = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false),
                    Address = table.Column<string>(type: "TEXT", maxLength: 500, nullable: false),
                    Baqaya = table.Column<decimal>(type: "TEXT", precision: 18, scale: 2, nullable: false),
                    Dirham = table.Column<decimal>(type: "TEXT", precision: 18, scale: 2, nullable: false),
                    Pkr = table.Column<decimal>(type: "TEXT", precision: 18, scale: 2, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "TEXT", nullable: true),
                    IsDeleted = table.Column<bool>(type: "INTEGER", nullable: false),
                    DeletedAt = table.Column<DateTime>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_HisaabRegisterEntries", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "RoznamchaEntries",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    SerialNo = table.Column<int>(type: "INTEGER", nullable: false),
                    Date = table.Column<DateTime>(type: "TEXT", nullable: false),
                    Details = table.Column<string>(type: "TEXT", maxLength: 500, nullable: false),
                    Banam = table.Column<decimal>(type: "TEXT", precision: 18, scale: 2, nullable: false),
                    Jama = table.Column<decimal>(type: "TEXT", precision: 18, scale: 2, nullable: false),
                    Baqaya = table.Column<decimal>(type: "TEXT", precision: 18, scale: 2, nullable: false),
                    SortOrder = table.Column<int>(type: "INTEGER", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "TEXT", nullable: true),
                    IsDeleted = table.Column<bool>(type: "INTEGER", nullable: false),
                    DeletedAt = table.Column<DateTime>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RoznamchaEntries", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "CustomerLedgerEntries",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    CustomerId = table.Column<int>(type: "INTEGER", nullable: false),
                    Date = table.Column<DateTime>(type: "TEXT", nullable: false),
                    Details = table.Column<string>(type: "TEXT", maxLength: 500, nullable: false),
                    Banam = table.Column<decimal>(type: "TEXT", precision: 18, scale: 2, nullable: false),
                    Jama = table.Column<decimal>(type: "TEXT", precision: 18, scale: 2, nullable: false),
                    Baqaya = table.Column<decimal>(type: "TEXT", precision: 18, scale: 2, nullable: false),
                    SortOrder = table.Column<int>(type: "INTEGER", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "TEXT", nullable: true),
                    IsDeleted = table.Column<bool>(type: "INTEGER", nullable: false),
                    DeletedAt = table.Column<DateTime>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CustomerLedgerEntries", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CustomerLedgerEntries_Customers_CustomerId",
                        column: x => x.CustomerId,
                        principalTable: "Customers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.InsertData(
                table: "AccountSequences",
                columns: new[] { "Id", "LastNumber" },
                values: new object[] { 1, 0 });

            migrationBuilder.InsertData(
                table: "AppSettings",
                columns: new[] { "Id", "AutoBackupOnExit", "BackupFolderPath", "BaqayaFormula", "BusinessName", "DefaultExchangeRate", "IsPinEnabled", "LanguageCode", "LogoPath", "PinHash", "PinSalt", "PrimaryCurrencyLabel", "PrintFooterNote", "SecondaryCurrencyLabel", "ThemeMode", "UseUrduNumerals" },
                values: new object[] { 1, true, null, "(Dirham * ExchangeRate) - Pkr", "حساب کتاب", 75.00m, false, "ur-PK", null, null, null, "AED", null, "PKR", "Light", false });

            migrationBuilder.CreateIndex(
                name: "IX_ChangeLogs_ChangedAt",
                table: "ChangeLogs",
                column: "ChangedAt");

            migrationBuilder.CreateIndex(
                name: "IX_CustomerLedgerEntries_CustomerId_Date_SortOrder",
                table: "CustomerLedgerEntries",
                columns: new[] { "CustomerId", "Date", "SortOrder" });

            migrationBuilder.CreateIndex(
                name: "IX_Customers_AccountNumber",
                table: "Customers",
                column: "AccountNumber",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Customers_Name",
                table: "Customers",
                column: "Name");

            migrationBuilder.CreateIndex(
                name: "IX_Customers_Phone",
                table: "Customers",
                column: "Phone");

            migrationBuilder.CreateIndex(
                name: "IX_HisaabRegisterEntries_Date",
                table: "HisaabRegisterEntries",
                column: "Date");

            migrationBuilder.CreateIndex(
                name: "IX_HisaabRegisterEntries_Receiver",
                table: "HisaabRegisterEntries",
                column: "Receiver");

            migrationBuilder.CreateIndex(
                name: "IX_HisaabRegisterEntries_Sender",
                table: "HisaabRegisterEntries",
                column: "Sender");

            migrationBuilder.CreateIndex(
                name: "IX_HisaabRegisterEntries_SerialNo",
                table: "HisaabRegisterEntries",
                column: "SerialNo");

            migrationBuilder.CreateIndex(
                name: "IX_RoznamchaEntries_Date_SortOrder",
                table: "RoznamchaEntries",
                columns: new[] { "Date", "SortOrder" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AccountSequences");

            migrationBuilder.DropTable(
                name: "AppSettings");

            migrationBuilder.DropTable(
                name: "ChangeLogs");

            migrationBuilder.DropTable(
                name: "CustomerLedgerEntries");

            migrationBuilder.DropTable(
                name: "HisaabRegisterEntries");

            migrationBuilder.DropTable(
                name: "RoznamchaEntries");

            migrationBuilder.DropTable(
                name: "Customers");
        }
    }
}
