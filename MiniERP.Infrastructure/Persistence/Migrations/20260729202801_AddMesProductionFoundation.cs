using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MiniERP.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddMesProductionFoundation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "Kind",
                table: "Warehouses",
                type: "int",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.AddColumn<Guid>(
                name: "ProductionOrderConfirmationId",
                table: "StockMovements",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "ProductionOrderId",
                table: "StockMovements",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "ParentProductionOrderId",
                table: "ProductionOrders",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "PlannedEnd",
                table: "ProductionOrders",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "PlannedStart",
                table: "ProductionOrders",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ProducedQuantity",
                table: "ProductionOrders",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<byte[]>(
                name: "RowVersion",
                table: "ProductionOrders",
                type: "rowversion",
                rowVersion: true,
                nullable: false,
                defaultValue: new byte[0]);

            migrationBuilder.AddColumn<int>(
                name: "ScrappedQuantity",
                table: "ProductionOrders",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<Guid>(
                name: "WarehouseId",
                table: "ProductionOrders",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.Sql("""
                UPDATE po
                SET po.WarehouseId = w.Id
                FROM ProductionOrders po
                CROSS APPLY (
                    SELECT TOP 1 Id
                    FROM Warehouses wh
                    WHERE wh.TenantId = po.TenantId AND wh.IsDefault = 1 AND wh.IsActive = 1
                    ORDER BY wh.CreatedAt
                ) w
                WHERE po.WarehouseId IS NULL;

                UPDATE po
                SET po.WarehouseId = w.Id
                FROM ProductionOrders po
                CROSS APPLY (
                    SELECT TOP 1 Id
                    FROM Warehouses wh
                    WHERE wh.TenantId = po.TenantId AND wh.IsActive = 1
                    ORDER BY wh.IsDefault DESC, wh.CreatedAt
                ) w
                WHERE po.WarehouseId IS NULL;
                """);

            migrationBuilder.AlterColumn<Guid>(
                name: "WarehouseId",
                table: "ProductionOrders",
                type: "uniqueidentifier",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier",
                oldNullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ScrappedQuantity",
                table: "ProductionOrderOperations",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<DateTime>(
                name: "StartedAt",
                table: "ProductionOrderOperations",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "WorkCenterCode",
                table: "ProductionOrderOperations",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "WorkCenterId",
                table: "ProductionOrderOperations",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "WorkCenterName",
                table: "ProductionOrderOperations",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "BackflushOperationId",
                table: "ProductionOrderLines",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "IssuedQuantity",
                table: "ProductionOrderLines",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "ReservedQuantity",
                table: "ProductionOrderLines",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<Guid>(
                name: "WorkCenterId",
                table: "BomOperations",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "BackflushOperationId",
                table: "BomLines",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "ProductionOrderConfirmations",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    ProductionOrderId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ProductionOrderOperationId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Quantity = table.Column<int>(type: "int", nullable: false),
                    ScrapQuantity = table.Column<int>(type: "int", nullable: false),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    ScrapReason = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    IsReversed = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProductionOrderConfirmations", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ProductionOrderConfirmations_ProductionOrderOperations_ProductionOrderOperationId",
                        column: x => x.ProductionOrderOperationId,
                        principalTable: "ProductionOrderOperations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ProductionOrderConfirmations_ProductionOrders_ProductionOrderId",
                        column: x => x.ProductionOrderId,
                        principalTable: "ProductionOrders",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "WorkCenters",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    Code = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    Name = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    CapacityPerHour = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WorkCenters", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_StockMovements_ProductionOrderConfirmationId",
                table: "StockMovements",
                column: "ProductionOrderConfirmationId");

            migrationBuilder.CreateIndex(
                name: "IX_StockMovements_ProductionOrderId",
                table: "StockMovements",
                column: "ProductionOrderId");

            migrationBuilder.CreateIndex(
                name: "IX_ProductionOrders_ParentProductionOrderId",
                table: "ProductionOrders",
                column: "ParentProductionOrderId");

            migrationBuilder.CreateIndex(
                name: "IX_ProductionOrders_WarehouseId",
                table: "ProductionOrders",
                column: "WarehouseId");

            migrationBuilder.CreateIndex(
                name: "IX_BomOperations_WorkCenterId",
                table: "BomOperations",
                column: "WorkCenterId");

            migrationBuilder.CreateIndex(
                name: "IX_BomLines_BackflushOperationId",
                table: "BomLines",
                column: "BackflushOperationId");

            migrationBuilder.CreateIndex(
                name: "IX_ProductionOrderConfirmations_ProductionOrderId",
                table: "ProductionOrderConfirmations",
                column: "ProductionOrderId");

            migrationBuilder.CreateIndex(
                name: "IX_ProductionOrderConfirmations_ProductionOrderOperationId",
                table: "ProductionOrderConfirmations",
                column: "ProductionOrderOperationId");

            migrationBuilder.CreateIndex(
                name: "IX_WorkCenters_TenantId_Code",
                table: "WorkCenters",
                columns: new[] { "TenantId", "Code" },
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_BomLines_Operations_BackflushOperationId",
                table: "BomLines",
                column: "BackflushOperationId",
                principalTable: "Operations",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_BomOperations_WorkCenters_WorkCenterId",
                table: "BomOperations",
                column: "WorkCenterId",
                principalTable: "WorkCenters",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_ProductionOrders_ProductionOrders_ParentProductionOrderId",
                table: "ProductionOrders",
                column: "ParentProductionOrderId",
                principalTable: "ProductionOrders",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_ProductionOrders_Warehouses_WarehouseId",
                table: "ProductionOrders",
                column: "WarehouseId",
                principalTable: "Warehouses",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_StockMovements_ProductionOrderConfirmations_ProductionOrderConfirmationId",
                table: "StockMovements",
                column: "ProductionOrderConfirmationId",
                principalTable: "ProductionOrderConfirmations",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_StockMovements_ProductionOrders_ProductionOrderId",
                table: "StockMovements",
                column: "ProductionOrderId",
                principalTable: "ProductionOrders",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_BomLines_Operations_BackflushOperationId",
                table: "BomLines");

            migrationBuilder.DropForeignKey(
                name: "FK_BomOperations_WorkCenters_WorkCenterId",
                table: "BomOperations");

            migrationBuilder.DropForeignKey(
                name: "FK_ProductionOrders_ProductionOrders_ParentProductionOrderId",
                table: "ProductionOrders");

            migrationBuilder.DropForeignKey(
                name: "FK_ProductionOrders_Warehouses_WarehouseId",
                table: "ProductionOrders");

            migrationBuilder.DropForeignKey(
                name: "FK_StockMovements_ProductionOrderConfirmations_ProductionOrderConfirmationId",
                table: "StockMovements");

            migrationBuilder.DropForeignKey(
                name: "FK_StockMovements_ProductionOrders_ProductionOrderId",
                table: "StockMovements");

            migrationBuilder.DropTable(
                name: "ProductionOrderConfirmations");

            migrationBuilder.DropTable(
                name: "WorkCenters");

            migrationBuilder.DropIndex(
                name: "IX_StockMovements_ProductionOrderConfirmationId",
                table: "StockMovements");

            migrationBuilder.DropIndex(
                name: "IX_StockMovements_ProductionOrderId",
                table: "StockMovements");

            migrationBuilder.DropIndex(
                name: "IX_ProductionOrders_ParentProductionOrderId",
                table: "ProductionOrders");

            migrationBuilder.DropIndex(
                name: "IX_ProductionOrders_WarehouseId",
                table: "ProductionOrders");

            migrationBuilder.DropIndex(
                name: "IX_BomOperations_WorkCenterId",
                table: "BomOperations");

            migrationBuilder.DropIndex(
                name: "IX_BomLines_BackflushOperationId",
                table: "BomLines");

            migrationBuilder.DropColumn(
                name: "Kind",
                table: "Warehouses");

            migrationBuilder.DropColumn(
                name: "ProductionOrderConfirmationId",
                table: "StockMovements");

            migrationBuilder.DropColumn(
                name: "ProductionOrderId",
                table: "StockMovements");

            migrationBuilder.DropColumn(
                name: "ParentProductionOrderId",
                table: "ProductionOrders");

            migrationBuilder.DropColumn(
                name: "PlannedEnd",
                table: "ProductionOrders");

            migrationBuilder.DropColumn(
                name: "PlannedStart",
                table: "ProductionOrders");

            migrationBuilder.DropColumn(
                name: "ProducedQuantity",
                table: "ProductionOrders");

            migrationBuilder.DropColumn(
                name: "RowVersion",
                table: "ProductionOrders");

            migrationBuilder.DropColumn(
                name: "ScrappedQuantity",
                table: "ProductionOrders");

            migrationBuilder.DropColumn(
                name: "WarehouseId",
                table: "ProductionOrders");

            migrationBuilder.DropColumn(
                name: "ScrappedQuantity",
                table: "ProductionOrderOperations");

            migrationBuilder.DropColumn(
                name: "StartedAt",
                table: "ProductionOrderOperations");

            migrationBuilder.DropColumn(
                name: "WorkCenterCode",
                table: "ProductionOrderOperations");

            migrationBuilder.DropColumn(
                name: "WorkCenterId",
                table: "ProductionOrderOperations");

            migrationBuilder.DropColumn(
                name: "WorkCenterName",
                table: "ProductionOrderOperations");

            migrationBuilder.DropColumn(
                name: "BackflushOperationId",
                table: "ProductionOrderLines");

            migrationBuilder.DropColumn(
                name: "IssuedQuantity",
                table: "ProductionOrderLines");

            migrationBuilder.DropColumn(
                name: "ReservedQuantity",
                table: "ProductionOrderLines");

            migrationBuilder.DropColumn(
                name: "WorkCenterId",
                table: "BomOperations");

            migrationBuilder.DropColumn(
                name: "BackflushOperationId",
                table: "BomLines");
        }
    }
}
