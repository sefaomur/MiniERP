using MiniERP.Application.Common.Interfaces;
using MiniERP.Application.DTOs.Report;
using MiniERP.Application.Services.Interfaces;
using MiniERP.Domain.Entities;
using MiniERP.Domain.Enums;

namespace MiniERP.Application.Services;

public class ReportService : IReportService
{
    private readonly IProductStockRepository _stockRepository;
    private readonly IStockMovementRepository _movementRepository;

    public ReportService(
        IProductStockRepository stockRepository,
        IStockMovementRepository movementRepository)
    {
        _stockRepository = stockRepository;
        _movementRepository = movementRepository;
    }

    public async Task<StockValuationDto> GetStockValuationAsync()
    {
        var balances = (await _stockRepository.GetAllAsync())
            .Where(s => s.Quantity != 0)
            .ToList();

        var lines = balances
            .Select(s =>
            {
                var salesPrice = s.Product?.Price ?? 0m;
                var stockValue = s.Quantity * s.AverageCost;
                var potentialRevenue = s.Quantity * salesPrice;

                return new StockValuationLineDto
                {
                    ProductId = s.ProductId,
                    ProductName = s.Product?.Name ?? "",
                    Sku = s.Product?.Sku ?? "",
                    WarehouseId = s.WarehouseId,
                    WarehouseName = s.Warehouse?.Name ?? "",
                    Quantity = s.Quantity,
                    AverageCost = s.AverageCost,
                    StockValue = stockValue,
                    SalesPrice = salesPrice,
                    PotentialRevenue = potentialRevenue,
                    PotentialMargin = potentialRevenue - stockValue
                };
            })
            .OrderByDescending(l => l.StockValue)
            .ThenBy(l => l.ProductName)
            .ToList();

        return new StockValuationDto
        {
            TotalQuantity = lines.Sum(l => l.Quantity),
            TotalStockValue = lines.Sum(l => l.StockValue),
            TotalPotentialRevenue = lines.Sum(l => l.PotentialRevenue),
            TotalPotentialMargin = lines.Sum(l => l.PotentialMargin),
            MissingCostLineCount = lines.Count(l => l.AverageCost == 0),
            Lines = lines
        };
    }

    public async Task<ProfitabilityDto> GetProfitabilityAsync(DateTime? from = null, DateTime? to = null)
    {
        var start = (from ?? DateTime.UtcNow.AddDays(-30)).Date;
        var end = (to ?? DateTime.UtcNow).Date.AddDays(1).AddTicks(-1);

        // Satış iadesi / belge iptali cirodan ve maliyetten netlenir.
        var movements = (await _movementRepository.GetAllAsync())
            .Where(m =>
                (m.Category == StockMovementCategory.Sales && m.Type == StockMovementType.Issue) ||
                (m.Category == StockMovementCategory.SalesReturn && m.Type == StockMovementType.Entry))
            .Where(m => m.CreatedAt >= start && m.CreatedAt <= end)
            .ToList();

        var lines = movements
            .GroupBy(m => m.ProductId)
            .Select(g =>
            {
                var revenue = g.Sum(m => SignedQuantity(m) * m.UnitPrice);
                var cost = g.Sum(m => SignedQuantity(m) * m.UnitCost);
                var margin = revenue - cost;

                return new ProfitabilityLineDto
                {
                    ProductId = g.Key,
                    ProductName = g.First().Product?.Name ?? "",
                    Sku = g.First().Product?.Sku ?? "",
                    SoldQuantity = g.Sum(SignedQuantity),
                    Revenue = revenue,
                    Cost = cost,
                    GrossMargin = margin,
                    MarginPercent = revenue == 0 ? 0 : Math.Round(margin / revenue * 100, 2)
                };
            })
            .OrderByDescending(l => l.GrossMargin)
            .ToList();

        var totalRevenue = lines.Sum(l => l.Revenue);
        var totalCost = lines.Sum(l => l.Cost);

        return new ProfitabilityDto
        {
            From = start,
            To = end,
            TotalRevenue = totalRevenue,
            TotalCost = totalCost,
            TotalMargin = totalRevenue - totalCost,
            MarginPercent = totalRevenue == 0
                ? 0
                : Math.Round((totalRevenue - totalCost) / totalRevenue * 100, 2),
            Lines = lines
        };
    }

    private static int SignedQuantity(StockMovement movement) =>
        movement.Category == StockMovementCategory.SalesReturn ? -movement.Quantity : movement.Quantity;
}
