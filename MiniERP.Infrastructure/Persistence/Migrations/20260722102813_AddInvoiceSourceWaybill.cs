using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MiniERP.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddInvoiceSourceWaybill : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "SourceWaybillId",
                table: "Invoices",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Invoices_SourceWaybillId",
                table: "Invoices",
                column: "SourceWaybillId",
                unique: true,
                filter: "[SourceWaybillId] IS NOT NULL");

            migrationBuilder.AddForeignKey(
                name: "FK_Invoices_Invoices_SourceWaybillId",
                table: "Invoices",
                column: "SourceWaybillId",
                principalTable: "Invoices",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Invoices_Invoices_SourceWaybillId",
                table: "Invoices");

            migrationBuilder.DropIndex(
                name: "IX_Invoices_SourceWaybillId",
                table: "Invoices");

            migrationBuilder.DropColumn(
                name: "SourceWaybillId",
                table: "Invoices");
        }
    }
}
