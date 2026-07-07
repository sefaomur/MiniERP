using MiniERP.Application.Common.Interfaces;
using MiniERP.Application.DTOs.Dashboard;
using MiniERP.Application.Services.Interfaces;
using MiniERP.Domain.Enums;

namespace MiniERP.Application.Services;

public class DashboardService : IDashboardService
{
    private readonly IProductRepository _productRepository;
    private readonly ICustomerRepository _customerRepository;

    public DashboardService(IProductRepository productRepository, ICustomerRepository customerRepository)
    {
        _productRepository = productRepository;
        _customerRepository = customerRepository;
    }

    public async Task<DashboardKpiDto> GetKpisAsync()
    {
        var products = await _productRepository.GetAllAsync();
        var customers = await _customerRepository.GetAllAsync();

        return new DashboardKpiDto
        {
            // Ürün sayısı
            TotalProducts = products.Count(),
            
            // Toplam Stok Değeri: Her ürünün fiyatı ile mevcut stoğunun çarpımlarının toplamı
            TotalStockValue = products.Sum(p => p.Price * p.CurrentStock),
            
            // Müşteri sayısı (Type == 1)
            TotalCustomers = customers.Count(c => c.Type == CustomerType.Customer),
            
            // Tedarikçi sayısı (Type == 2)
            TotalSuppliers = customers.Count(c => c.Type == CustomerType.Supplier)
        };
    }
}