using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MiniERP.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddStockMovementTaxAndCategory : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "Category",
                table: "StockMovements",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<decimal>(
                name: "LineTotal",
                table: "StockMovements",
                type: "decimal(18,2)",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "TaxAmount",
                table: "StockMovements",
                type: "decimal(18,2)",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "TaxRate",
                table: "StockMovements",
                type: "decimal(18,2)",
                nullable: false,
                defaultValue: 0m);

            // Mevcut kayıtları anlamlı değerlere taşı:
            // Fiziksel yönü (Type) iş kategorisine eşle (Entry→Purchase, Issue→Sales)
            // ve KDV'siz eski kayıtlar için satır toplamını hesapla.
            migrationBuilder.Sql(
                "UPDATE StockMovements SET " +
                "Category = CASE WHEN Type = 1 THEN 1 ELSE 2 END, " +
                "LineTotal = Quantity * UnitPrice;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Category",
                table: "StockMovements");

            migrationBuilder.DropColumn(
                name: "LineTotal",
                table: "StockMovements");

            migrationBuilder.DropColumn(
                name: "TaxAmount",
                table: "StockMovements");

            migrationBuilder.DropColumn(
                name: "TaxRate",
                table: "StockMovements");
        }
    }
}
