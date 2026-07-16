using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MiniERP.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class LinkStockMovementsToInvoices : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<string>(
                name: "TenantId",
                table: "Invoices",
                type: "nvarchar(450)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");

            migrationBuilder.AlterColumn<string>(
                name: "InvoiceNumber",
                table: "Invoices",
                type: "nvarchar(450)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");

            migrationBuilder.AddColumn<string>(
                name: "ExternalInvoiceNumber",
                table: "Invoices",
                type: "nvarchar(450)",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "StockMovementId",
                table: "InvoiceLines",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Invoices_TenantId_CustomerId_ExternalInvoiceNumber",
                table: "Invoices",
                columns: new[] { "TenantId", "CustomerId", "ExternalInvoiceNumber" },
                unique: true,
                filter: "[ExternalInvoiceNumber] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Invoices_TenantId_InvoiceNumber",
                table: "Invoices",
                columns: new[] { "TenantId", "InvoiceNumber" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_InvoiceLines_StockMovementId",
                table: "InvoiceLines",
                column: "StockMovementId",
                unique: true,
                filter: "[StockMovementId] IS NOT NULL");

            migrationBuilder.AddForeignKey(
                name: "FK_InvoiceLines_StockMovements_StockMovementId",
                table: "InvoiceLines",
                column: "StockMovementId",
                principalTable: "StockMovements",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_InvoiceLines_StockMovements_StockMovementId",
                table: "InvoiceLines");

            migrationBuilder.DropIndex(
                name: "IX_Invoices_TenantId_CustomerId_ExternalInvoiceNumber",
                table: "Invoices");

            migrationBuilder.DropIndex(
                name: "IX_Invoices_TenantId_InvoiceNumber",
                table: "Invoices");

            migrationBuilder.DropIndex(
                name: "IX_InvoiceLines_StockMovementId",
                table: "InvoiceLines");

            migrationBuilder.DropColumn(
                name: "ExternalInvoiceNumber",
                table: "Invoices");

            migrationBuilder.DropColumn(
                name: "StockMovementId",
                table: "InvoiceLines");

            migrationBuilder.AlterColumn<string>(
                name: "TenantId",
                table: "Invoices",
                type: "nvarchar(max)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(450)");

            migrationBuilder.AlterColumn<string>(
                name: "InvoiceNumber",
                table: "Invoices",
                type: "nvarchar(max)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(450)");
        }
    }
}
