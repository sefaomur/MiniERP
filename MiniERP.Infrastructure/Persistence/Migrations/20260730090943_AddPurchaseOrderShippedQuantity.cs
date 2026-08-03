using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MiniERP.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddPurchaseOrderShippedQuantity : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "ShippedQuantity",
                table: "PurchaseOrderLines",
                type: "int",
                nullable: false,
                defaultValue: 0);

            // Eski modelde mal kabul anında ReceivedQuantity artıyordu; bu aslında
            // "belgeye alınan" miktardı. Önce onu ShippedQuantity'e taşı.
            migrationBuilder.Sql("UPDATE PurchaseOrderLines SET ShippedQuantity = ReceivedQuantity;");

            // ReceivedQuantity artık yalnızca depo onayı verilmiş belgeleri temsil eder.
            migrationBuilder.Sql(@"
UPDATE pol
SET ReceivedQuantity = ISNULL((
        SELECT SUM(il.Quantity)
        FROM InvoiceLines il
        INNER JOIN Invoices i ON i.Id = il.InvoiceId
        WHERE i.SourcePurchaseOrderId = pol.PurchaseOrderId
          AND il.ProductId = pol.ProductId
          AND i.Status <> 4
    ), 0)
FROM PurchaseOrderLines pol
WHERE EXISTS (
    SELECT 1 FROM Invoices i2 WHERE i2.SourcePurchaseOrderId = pol.PurchaseOrderId
);");

            migrationBuilder.Sql(@"
UPDATE po
SET Status = CASE
        WHEN EXISTS (SELECT 1 FROM PurchaseOrderLines l WHERE l.PurchaseOrderId = po.Id)
             AND NOT EXISTS (SELECT 1 FROM PurchaseOrderLines l WHERE l.PurchaseOrderId = po.Id AND l.ReceivedQuantity < l.Quantity)
            THEN 5
        WHEN EXISTS (SELECT 1 FROM PurchaseOrderLines l WHERE l.PurchaseOrderId = po.Id AND l.ShippedQuantity > l.ReceivedQuantity)
            THEN 6
        WHEN EXISTS (SELECT 1 FROM PurchaseOrderLines l WHERE l.PurchaseOrderId = po.Id AND l.ReceivedQuantity > 0)
            THEN 4
        ELSE 2
    END
FROM PurchaseOrders po
WHERE po.Status IN (4, 5);");

            // Depo onayı bekleyen sevk irsaliyeli satış siparişleri 'Sevk edildi' değil 'Sevk sürecinde'.
            migrationBuilder.Sql(@"
UPDATE so
SET Status = 5
FROM SalesOrders so
INNER JOIN Invoices i ON i.Id = so.FulfilledInvoiceId
WHERE so.Status = 4 AND i.Status = 4;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("UPDATE SalesOrders SET Status = 4 WHERE Status = 5;");
            migrationBuilder.Sql("UPDATE PurchaseOrders SET Status = 4 WHERE Status = 6;");
            migrationBuilder.Sql("UPDATE PurchaseOrderLines SET ReceivedQuantity = ShippedQuantity WHERE ShippedQuantity > ReceivedQuantity;");

            migrationBuilder.DropColumn(
                name: "ShippedQuantity",
                table: "PurchaseOrderLines");
        }
    }
}
