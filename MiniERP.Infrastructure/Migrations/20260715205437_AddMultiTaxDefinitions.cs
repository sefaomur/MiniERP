using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MiniERP.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddMultiTaxDefinitions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "TaxDefinitions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Code = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    CalculationType = table.Column<int>(type: "int", nullable: false),
                    DefaultValue = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Applicability = table.Column<int>(type: "int", nullable: false),
                    IsDefault = table.Column<bool>(type: "bit", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TaxDefinitions", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "InvoiceLineTaxes",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    InvoiceLineId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TaxDefinitionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TaxName = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    TaxCode = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    CalculationType = table.Column<int>(type: "int", nullable: false),
                    AppliedValue = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    TaxAmount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_InvoiceLineTaxes", x => x.Id);
                    table.ForeignKey(
                        name: "FK_InvoiceLineTaxes_InvoiceLines_InvoiceLineId",
                        column: x => x.InvoiceLineId,
                        principalTable: "InvoiceLines",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_InvoiceLineTaxes_TaxDefinitions_TaxDefinitionId",
                        column: x => x.TaxDefinitionId,
                        principalTable: "TaxDefinitions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "StockMovementTaxes",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    StockMovementId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TaxDefinitionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TaxName = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    TaxCode = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    CalculationType = table.Column<int>(type: "int", nullable: false),
                    AppliedValue = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    TaxAmount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StockMovementTaxes", x => x.Id);
                    table.ForeignKey(
                        name: "FK_StockMovementTaxes_StockMovements_StockMovementId",
                        column: x => x.StockMovementId,
                        principalTable: "StockMovements",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_StockMovementTaxes_TaxDefinitions_TaxDefinitionId",
                        column: x => x.TaxDefinitionId,
                        principalTable: "TaxDefinitions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_InvoiceLineTaxes_InvoiceLineId_TaxDefinitionId",
                table: "InvoiceLineTaxes",
                columns: new[] { "InvoiceLineId", "TaxDefinitionId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_InvoiceLineTaxes_TaxDefinitionId",
                table: "InvoiceLineTaxes",
                column: "TaxDefinitionId");

            migrationBuilder.CreateIndex(
                name: "IX_StockMovementTaxes_StockMovementId_TaxDefinitionId",
                table: "StockMovementTaxes",
                columns: new[] { "StockMovementId", "TaxDefinitionId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_StockMovementTaxes_TaxDefinitionId",
                table: "StockMovementTaxes",
                column: "TaxDefinitionId");

            migrationBuilder.CreateIndex(
                name: "IX_TaxDefinitions_TenantId_Code",
                table: "TaxDefinitions",
                columns: new[] { "TenantId", "Code" },
                unique: true);

            // Her tenant için varsayılan KDV tanımı oluştur ve eski tekil KDV verilerini
            // yeni çoklu vergi tablolarına taşı.
            migrationBuilder.Sql(@"
                INSERT INTO TaxDefinitions
                    (Id, TenantId, Name, Code, CalculationType, DefaultValue,
                     Applicability, IsDefault, IsActive, CreatedAt, UpdatedAt)
                SELECT NEWID(), tenants.TenantId, N'KDV', N'KDV', 1, 20,
                       3, 1, 1, SYSUTCDATETIME(), NULL
                FROM (
                    SELECT TenantId FROM StockMovements
                    UNION
                    SELECT TenantId FROM Invoices
                ) tenants
                WHERE NOT EXISTS (
                    SELECT 1 FROM TaxDefinitions td
                    WHERE td.TenantId = tenants.TenantId AND td.Code = N'KDV'
                );

                INSERT INTO StockMovementTaxes
                    (Id, TenantId, StockMovementId, TaxDefinitionId, TaxName,
                     TaxCode, CalculationType, AppliedValue, TaxAmount, CreatedAt, UpdatedAt)
                SELECT NEWID(), sm.TenantId, sm.Id, td.Id, N'KDV', N'KDV',
                       1, sm.TaxRate, sm.TaxAmount, sm.CreatedAt, NULL
                FROM StockMovements sm
                INNER JOIN TaxDefinitions td
                    ON td.TenantId = sm.TenantId AND td.Code = N'KDV'
                WHERE sm.TaxRate > 0;

                INSERT INTO InvoiceLineTaxes
                    (Id, TenantId, InvoiceLineId, TaxDefinitionId, TaxName,
                     TaxCode, CalculationType, AppliedValue, TaxAmount, CreatedAt, UpdatedAt)
                SELECT NEWID(), il.TenantId, il.Id, td.Id, N'KDV', N'KDV',
                       1, il.TaxRate, il.TaxAmount, il.CreatedAt, NULL
                FROM InvoiceLines il
                INNER JOIN TaxDefinitions td
                    ON td.TenantId = il.TenantId AND td.Code = N'KDV'
                WHERE il.TaxRate > 0;
            ");

            migrationBuilder.DropColumn(
                name: "TaxRate",
                table: "StockMovements");

            migrationBuilder.DropColumn(
                name: "TaxRate",
                table: "InvoiceLines");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "InvoiceLineTaxes");

            migrationBuilder.DropTable(
                name: "StockMovementTaxes");

            migrationBuilder.DropTable(
                name: "TaxDefinitions");

            migrationBuilder.AddColumn<decimal>(
                name: "TaxRate",
                table: "StockMovements",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "TaxRate",
                table: "InvoiceLines",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);
        }
    }
}
