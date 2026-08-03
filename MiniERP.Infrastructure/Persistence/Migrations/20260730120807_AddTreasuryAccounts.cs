using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MiniERP.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddTreasuryAccounts : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "TreasuryAccounts",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Type = table.Column<int>(type: "int", nullable: false),
                    AccountNumber = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: true),
                    Iban = table.Column<string>(type: "nvarchar(34)", maxLength: 34, nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TreasuryAccounts", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "AccountReconciliations",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    AccountId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PeriodStart = table.Column<DateTime>(type: "datetime2", nullable: false),
                    PeriodEnd = table.Column<DateTime>(type: "datetime2", nullable: false),
                    StatementDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    OpeningBalance = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    ExpectedClosingBalance = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    SystemClosingBalance = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Difference = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    IsReconciled = table.Column<bool>(type: "bit", nullable: false),
                    ReconciledAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Notes = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AccountReconciliations", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AccountReconciliations_TreasuryAccounts_AccountId",
                        column: x => x.AccountId,
                        principalTable: "TreasuryAccounts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AccountReconciliations_AccountId_PeriodEnd",
                table: "AccountReconciliations",
                columns: new[] { "AccountId", "PeriodEnd" });

            migrationBuilder.CreateIndex(
                name: "IX_TreasuryAccounts_TenantId_Name",
                table: "TreasuryAccounts",
                columns: new[] { "TenantId", "Name" });

            // Mevcut kiracılar için varsayılan Kasa/Banka
            migrationBuilder.Sql("""
                INSERT INTO TreasuryAccounts (Id, TenantId, Name, Type, AccountNumber, Iban, IsActive, CreatedAt, UpdatedAt)
                SELECT NEWID(), t.TenantId, N'Kasa', 1, NULL, NULL, 1, SYSUTCDATETIME(), NULL
                FROM (SELECT DISTINCT TenantId FROM Users UNION SELECT DISTINCT TenantId FROM Payments) t
                WHERE NOT EXISTS (
                    SELECT 1 FROM TreasuryAccounts a WHERE a.TenantId = t.TenantId AND a.Type = 1);

                INSERT INTO TreasuryAccounts (Id, TenantId, Name, Type, AccountNumber, Iban, IsActive, CreatedAt, UpdatedAt)
                SELECT NEWID(), t.TenantId, N'Banka', 2, NULL, NULL, 1, SYSUTCDATETIME(), NULL
                FROM (SELECT DISTINCT TenantId FROM Users UNION SELECT DISTINCT TenantId FROM Payments) t
                WHERE NOT EXISTS (
                    SELECT 1 FROM TreasuryAccounts a WHERE a.TenantId = t.TenantId AND a.Type = 2);
                """);

            migrationBuilder.AddColumn<Guid>(
                name: "AccountId",
                table: "Payments",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.Sql("""
                UPDATE p
                SET AccountId = CASE
                    WHEN p.Method = 1 THEN cash.Id
                    ELSE bank.Id
                END
                FROM Payments p
                INNER JOIN TreasuryAccounts cash ON cash.TenantId = p.TenantId AND cash.Type = 1
                INNER JOIN TreasuryAccounts bank ON bank.TenantId = p.TenantId AND bank.Type = 2
                WHERE p.AccountId IS NULL;
                """);

            migrationBuilder.AlterColumn<Guid>(
                name: "AccountId",
                table: "Payments",
                type: "uniqueidentifier",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier",
                oldNullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Payments_AccountId",
                table: "Payments",
                column: "AccountId");

            migrationBuilder.AddForeignKey(
                name: "FK_Payments_TreasuryAccounts_AccountId",
                table: "Payments",
                column: "AccountId",
                principalTable: "TreasuryAccounts",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Payments_TreasuryAccounts_AccountId",
                table: "Payments");

            migrationBuilder.DropTable(
                name: "AccountReconciliations");

            migrationBuilder.DropTable(
                name: "TreasuryAccounts");

            migrationBuilder.DropIndex(
                name: "IX_Payments_AccountId",
                table: "Payments");

            migrationBuilder.DropColumn(
                name: "AccountId",
                table: "Payments");
        }
    }
}
