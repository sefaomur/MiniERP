using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MiniERP.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddDocumentKindToInvoice : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "DocumentKind",
                table: "Invoices",
                type: "int",
                nullable: false,
                defaultValue: 1);

            // Mevcut kayıtlar Fatura (1) olarak işaretlensin.
            migrationBuilder.Sql("UPDATE [Invoices] SET [DocumentKind] = 1 WHERE [DocumentKind] = 0;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "DocumentKind",
                table: "Invoices");
        }
    }
}
