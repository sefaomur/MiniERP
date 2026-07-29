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
    private readonly IInvoiceRepository _invoiceRepository;
    private readonly IProductStockRepository _stockRepository;

    public DashboardService(
        IProductRepository productRepository,
        ICustomerRepository customerRepository,
        IStockMovementRepository stockMovementRepository,
        IInvoiceRepository invoiceRepository,
        IProductStockRepository stockRepository)
    {
        _productRepository = productRepository;
        _customerRepository = customerRepository;
        _stockMovementRepository = stockMovementRepository;
        _invoiceRepository = invoiceRepository;
        _stockRepository = stockRepository;
    }

    public async Task<DashboardKpiDto> GetKpisAsync()
    {
        var products = await _productRepository.GetAllAsync();
        var customers = await _customerRepository.GetAllAsync();

        var allProducts = products.ToList();
        var mainProducts = allProducts.Where(p => p.ParentProductId == null).ToList();
        var variants = allProducts.Where(p => p.ParentProductId != null).ToList();

        // Stok değeri maliyetten hesaplanır; satış fiyatı ayrıca potansiyel hasılat olarak verilir.
        var balances = await _stockRepository.GetAllAsync();
        var totalStockValue = balances.Sum(s => s.Quantity * s.AverageCost);

        var priceById = allProducts.ToDictionary(p => p.Id, p => p.Price);
        var totalStockSalesValue = balances.Sum(s =>
            s.Quantity * (priceById.TryGetValue(s.ProductId, out var price) ? price : 0m));

        var openInvoices = (await _invoiceRepository.GetAllAsync())
            .Where(i =>
                i.DocumentKind == DocumentKind.Invoice &&
                i.Status != InvoiceStatus.Draft &&
                i.Status != InvoiceStatus.PendingWarehouse &&
                i.RemainingAmount > 0)
            .ToList();

        var receivables = openInvoices.Where(i => i.Type == InvoiceType.Sales).ToList();
        var payables = openInvoices.Where(i => i.Type == InvoiceType.Purchase).ToList();

        return new DashboardKpiDto
        {
            TotalProducts = mainProducts.Count,
            TotalStockValue = totalStockValue,
            TotalStockSalesValue = totalStockSalesValue,
            TotalCustomers = customers.Count(c => c.Type == CustomerType.Customer),
            TotalSuppliers = customers.Count(c => c.Type == CustomerType.Supplier),
            TotalReceivables = receivables.Sum(i => i.RemainingAmount),
            TotalPayables = payables.Sum(i => i.RemainingAmount),
            OpenReceivableCount = receivables.Count,
            OpenPayableCount = payables.Count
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
