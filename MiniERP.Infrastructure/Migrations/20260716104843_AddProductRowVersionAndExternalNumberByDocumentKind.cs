using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MiniERP.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddProductRowVersionAndExternalNumberByDocumentKind : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Invoices_TenantId_CustomerId_ExternalInvoiceNumber",
                table: "Invoices");

            migrationBuilder.AddColumn<byte[]>(
                name: "RowVersion",
                table: "Products",
                type: "rowversion",
                rowVersion: true,
                nullable: false,
                defaultValue: new byte[0]);

            migrationBuilder.CreateIndex(
                name: "IX_Invoices_TenantId_CustomerId_ExternalInvoiceNumber_DocumentKind",
                table: "Invoices",
                columns: new[] { "TenantId", "CustomerId", "ExternalInvoiceNumber", "DocumentKind" },
                unique: true,
                filter: "[ExternalInvoiceNumber] IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Invoices_TenantId_CustomerId_ExternalInvoiceNumber_DocumentKind",
                table: "Invoices");

            migrationBuilder.DropColumn(
                name: "RowVersion",
                table: "Products");

            migrationBuilder.CreateIndex(
                name: "IX_Invoices_TenantId_CustomerId_ExternalInvoiceNumber",
                table: "Invoices",
                columns: new[] { "TenantId", "CustomerId", "ExternalInvoiceNumber" },
                unique: true,
                filter: "[ExternalInvoiceNumber] IS NOT NULL");
        }
    }
}
