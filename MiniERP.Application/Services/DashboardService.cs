using MiniERP.Application.Common.Interfaces;
using MiniERP.Application.DTOs.Dashboard;
using MiniERP.Application.Services.Interfaces;
using MiniERP.Domain.Enums;

namespace MiniERP.Application.Services;

public class DashboardService : IDashboardService
{
    private readonly IProductRepository _productRepository;
    private readonly ICustomerRepository _customerRepository;
    private readonly IStockMovementRepository _stockMovementRepository;

    public DashboardService(
        IProductRepository productRepository,
        ICustomerRepository customerRepository,
        IStockMovementRepository stockMovementRepository)
    {
        _productRepository = productRepository;
        _customerRepository = customerRepository;
        _stockMovementRepository = stockMovementRepository;
    }

    public async Task<DashboardKpiDto> GetKpisAsync()
    {
        var products = await _productRepository.GetAllAsync();
        var customers = await _customerRepository.GetAllAsync();

        var allProducts = products.ToList();
        var mainProducts = allProducts.Where(p => p.ParentProductId == null).ToList();
        var variants = allProducts.Where(p => p.ParentProductId != null).ToList();

        var totalStockValue = mainProducts.Sum(main =>
        {
            var productVariants = variants.Where(v => v.ParentProductId == main.Id).ToList();
            if (productVariants.Count > 0)
                return productVariants.Sum(v => v.Price * v.CurrentStock);

            return main.Price * main.CurrentStock;
        });

        return new DashboardKpiDto
        {
            TotalProducts = mainProducts.Count,
            TotalStockValue = totalStockValue,
            TotalCustomers = customers.Count(c => c.Type == CustomerType.Customer),
            TotalSuppliers = customers.Count(c => c.Type == CustomerType.Supplier)
        };
    }

    public async Task<IEnumerable<WeeklySalesDto>> GetWeeklySalesAsync()
    {
        var movements = await _stockMovementRepository.GetAllAsync();
        var weekAgo = DateTime.UtcNow.AddDays(-7);

        var dayNames = new[] { "Paz", "Pzt", "Sal", "Çar", "Per", "Cum", "Cmt" };

        return movements
            .Where(m => m.Type == StockMovementType.Issue && m.CreatedAt >= weekAgo)
            .GroupBy(m => m.CreatedAt.DayOfWeek)
            .Select(g => new WeeklySalesDto
            {
                Day = dayNames[(int)g.Key],
                Total = g.Sum(m => m.Quantity * m.UnitPrice)
            })
            .OrderBy(x => Array.IndexOf(dayNames, x.Day))
            .ToList();
    }
}
