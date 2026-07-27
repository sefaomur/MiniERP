using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MiniERP.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddSalesOrderFulfillment : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "FulfilledInvoiceId",
                table: "SalesOrders",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_SalesOrders_FulfilledInvoiceId",
                table: "SalesOrders",
                column: "FulfilledInvoiceId");

            migrationBuilder.AddForeignKey(
                name: "FK_SalesOrders_Invoices_FulfilledInvoiceId",
                table: "SalesOrders",
                column: "FulfilledInvoiceId",
                principalTable: "Invoices",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_SalesOrders_Invoices_FulfilledInvoiceId",
                table: "SalesOrders");

            migrationBuilder.DropIndex(
                name: "IX_SalesOrders_FulfilledInvoiceId",
                table: "SalesOrders");

            migrationBuilder.DropColumn(
                name: "FulfilledInvoiceId",
                table: "SalesOrders");
        }
    }
}
