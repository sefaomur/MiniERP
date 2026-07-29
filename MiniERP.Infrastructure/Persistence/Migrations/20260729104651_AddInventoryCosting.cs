using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MiniERP.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddInventoryCosting : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "UnitCost",
                table: "StockMovements",
                type: "decimal(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "AverageCost",
                table: "ProductStocks",
                type: "decimal(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            // Geçmiş veri için maliyet ilklendirme: giriş hareketleri alış fiyatından,
            // bakiyeler bu girişlerin ağırlıklı ortalamasından (yoksa liste fiyatından) doldurulur.
            migrationBuilder.Sql("""
                UPDATE [StockMovements] SET [UnitCost] = [UnitPrice]
                WHERE [Type] = 1 AND [UnitPrice] > 0;

                UPDATE ps SET [AverageCost] = src.[AvgCost]
                FROM [ProductStocks] ps
                INNER JOIN (
                    SELECT [ProductId], [WarehouseId],
                           SUM([Quantity] * [UnitPrice]) / NULLIF(SUM([Quantity]), 0) AS [AvgCost]
                    FROM [StockMovements]
                    WHERE [Type] = 1 AND [UnitPrice] > 0
                    GROUP BY [ProductId], [WarehouseId]
                ) src ON src.[ProductId] = ps.[ProductId] AND src.[WarehouseId] = ps.[WarehouseId]
                WHERE src.[AvgCost] IS NOT NULL;

                UPDATE ps SET [AverageCost] = p.[Price]
                FROM [ProductStocks] ps
                INNER JOIN [Products] p ON p.[Id] = ps.[ProductId]
                WHERE ps.[AverageCost] = 0 AND ps.[Quantity] <> 0;

                UPDATE sm SET [UnitCost] = ps.[AverageCost]
                FROM [StockMovements] sm
                INNER JOIN [ProductStocks] ps
                    ON ps.[ProductId] = sm.[ProductId] AND ps.[WarehouseId] = sm.[WarehouseId]
                WHERE sm.[Type] = 2 AND sm.[UnitCost] = 0;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "UnitCost",
                table: "StockMovements");

            migrationBuilder.DropColumn(
                name: "AverageCost",
                table: "ProductStocks");
        }
    }
}
