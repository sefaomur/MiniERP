using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MiniERP.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddAdjustmentDocuments : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "AffectsStock",
                table: "Invoices",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<decimal>(
                name: "AppliedToSourceAmount",
                table: "Invoices",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<Guid>(
                name: "SourceInvoiceId",
                table: "Invoices",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Invoices_SourceInvoiceId",
                table: "Invoices",
                column: "SourceInvoiceId",
                filter: "[SourceInvoiceId] IS NOT NULL");

            migrationBuilder.AddForeignKey(
                name: "FK_Invoices_Invoices_SourceInvoiceId",
                table: "Invoices",
                column: "SourceInvoiceId",
                principalTable: "Invoices",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Invoices_Invoices_SourceInvoiceId",
                table: "Invoices");

            migrationBuilder.DropIndex(
                name: "IX_Invoices_SourceInvoiceId",
                table: "Invoices");

            migrationBuilder.DropColumn(
                name: "AffectsStock",
                table: "Invoices");

            migrationBuilder.DropColumn(
                name: "AppliedToSourceAmount",
                table: "Invoices");

            migrationBuilder.DropColumn(
                name: "SourceInvoiceId",
                table: "Invoices");
        }
    }
}
