using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MiniERP.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddInvoiceSourcePurchaseOrder : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "SourcePurchaseOrderId",
                table: "Invoices",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Invoices_SourcePurchaseOrderId",
                table: "Invoices",
                column: "SourcePurchaseOrderId",
                filter: "[SourcePurchaseOrderId] IS NOT NULL");

            migrationBuilder.AddForeignKey(
                name: "FK_Invoices_PurchaseOrders_SourcePurchaseOrderId",
                table: "Invoices",
                column: "SourcePurchaseOrderId",
                principalTable: "PurchaseOrders",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Invoices_PurchaseOrders_SourcePurchaseOrderId",
                table: "Invoices");

            migrationBuilder.DropIndex(
                name: "IX_Invoices_SourcePurchaseOrderId",
                table: "Invoices");

            migrationBuilder.DropColumn(
                name: "SourcePurchaseOrderId",
                table: "Invoices");
        }
    }
}
