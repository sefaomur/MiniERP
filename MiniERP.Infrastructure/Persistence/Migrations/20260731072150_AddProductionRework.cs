using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MiniERP.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddProductionRework : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "ReworkedQuantity",
                table: "ProductionOrders",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "ReworkedQuantity",
                table: "ProductionOrderOperations",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AlterColumn<string>(
                name: "ScrapReason",
                table: "ProductionOrderConfirmations",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldNullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ReworkQuantity",
                table: "ProductionOrderConfirmations",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "ReworkReason",
                table: "ProductionOrderConfirmations",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ReworkedQuantity",
                table: "ProductionOrders");

            migrationBuilder.DropColumn(
                name: "ReworkedQuantity",
                table: "ProductionOrderOperations");

            migrationBuilder.DropColumn(
                name: "ReworkQuantity",
                table: "ProductionOrderConfirmations");

            migrationBuilder.DropColumn(
                name: "ReworkReason",
                table: "ProductionOrderConfirmations");

            migrationBuilder.AlterColumn<string>(
                name: "ScrapReason",
                table: "ProductionOrderConfirmations",
                type: "nvarchar(max)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(200)",
                oldMaxLength: 200,
                oldNullable: true);
        }
    }
}
