using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MiniERP.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddSalesPartialShipment : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_SalesOrders_Invoices_FulfilledInvoiceId",
                table: "SalesOrders");

            migrationBuilder.RenameColumn(
                name: "FulfilledInvoiceId",
                table: "SalesOrders",
                newName: "LastFulfilledInvoiceId");

            migrationBuilder.RenameIndex(
                name: "IX_SalesOrders_FulfilledInvoiceId",
                table: "SalesOrders",
                newName: "IX_SalesOrders_LastFulfilledInvoiceId");

            migrationBuilder.AddColumn<int>(
                name: "DeliveredQuantity",
                table: "SalesOrderLines",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "ShippedQuantity",
                table: "SalesOrderLines",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<Guid>(
                name: "SourceSalesOrderId",
                table: "Invoices",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Invoices_SourceSalesOrderId",
                table: "Invoices",
                column: "SourceSalesOrderId",
                filter: "[SourceSalesOrderId] IS NOT NULL");

            migrationBuilder.AddForeignKey(
                name: "FK_Invoices_SalesOrders_SourceSalesOrderId",
                table: "Invoices",
                column: "SourceSalesOrderId",
                principalTable: "SalesOrders",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_SalesOrders_Invoices_LastFulfilledInvoiceId",
                table: "SalesOrders",
                column: "LastFulfilledInvoiceId",
                principalTable: "Invoices",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            // Mevcut sevk kayıtlarını yeni modele taşı: irsaliye ↔ sipariş bağı + miktar.
            migrationBuilder.Sql("""
                UPDATE i
                SET i.SourceSalesOrderId = so.Id
                FROM Invoices i
                INNER JOIN SalesOrders so ON so.LastFulfilledInvoiceId = i.Id;

                UPDATE sol
                SET
                    sol.ShippedQuantity = sol.Quantity,
                    sol.DeliveredQuantity = CASE
                        WHEN i.Status = 2 THEN sol.Quantity  -- Issued
                        ELSE 0
                    END
                FROM SalesOrderLines sol
                INNER JOIN SalesOrders so ON so.Id = sol.SalesOrderId
                INNER JOIN Invoices i ON i.Id = so.LastFulfilledInvoiceId
                WHERE so.LastFulfilledInvoiceId IS NOT NULL;

                UPDATE so
                SET so.Status = CASE
                    WHEN EXISTS (
                        SELECT 1 FROM SalesOrderLines l
                        WHERE l.SalesOrderId = so.Id AND l.ShippedQuantity > l.DeliveredQuantity
                    ) THEN 5  -- Shipping
                    WHEN EXISTS (
                        SELECT 1 FROM SalesOrderLines l
                        WHERE l.SalesOrderId = so.Id AND l.DeliveredQuantity > 0
                    ) AND EXISTS (
                        SELECT 1 FROM SalesOrderLines l
                        WHERE l.SalesOrderId = so.Id AND l.DeliveredQuantity < l.Quantity
                    ) THEN 6  -- PartiallyFulfilled
                    WHEN EXISTS (
                        SELECT 1 FROM SalesOrderLines l
                        WHERE l.SalesOrderId = so.Id
                    ) AND NOT EXISTS (
                        SELECT 1 FROM SalesOrderLines l
                        WHERE l.SalesOrderId = so.Id AND l.DeliveredQuantity < l.Quantity
                    ) THEN 4  -- Fulfilled
                    ELSE so.Status
                END
                FROM SalesOrders so
                WHERE so.LastFulfilledInvoiceId IS NOT NULL;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Invoices_SalesOrders_SourceSalesOrderId",
                table: "Invoices");

            migrationBuilder.DropForeignKey(
                name: "FK_SalesOrders_Invoices_LastFulfilledInvoiceId",
                table: "SalesOrders");

            migrationBuilder.DropIndex(
                name: "IX_Invoices_SourceSalesOrderId",
                table: "Invoices");

            migrationBuilder.DropColumn(
                name: "DeliveredQuantity",
                table: "SalesOrderLines");

            migrationBuilder.DropColumn(
                name: "ShippedQuantity",
                table: "SalesOrderLines");

            migrationBuilder.DropColumn(
                name: "SourceSalesOrderId",
                table: "Invoices");

            migrationBuilder.RenameColumn(
                name: "LastFulfilledInvoiceId",
                table: "SalesOrders",
                newName: "FulfilledInvoiceId");

            migrationBuilder.RenameIndex(
                name: "IX_SalesOrders_LastFulfilledInvoiceId",
                table: "SalesOrders",
                newName: "IX_SalesOrders_FulfilledInvoiceId");

            migrationBuilder.AddForeignKey(
                name: "FK_SalesOrders_Invoices_FulfilledInvoiceId",
                table: "SalesOrders",
                column: "FulfilledInvoiceId",
                principalTable: "Invoices",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }
    }
}
