using MiniERP.Application.Common.Interfaces;
using MiniERP.Application.Services;
using MiniERP.Domain.Entities;
using MiniERP.Domain.Enums;
using Moq;

namespace MiniERP.Tests.Services;

public class DashboardServiceTests
{
    [Fact]
    public async Task GetKpisAsync_ExcludesVariantsFromProductCount()
    {
        var mainId = Guid.NewGuid();
        var products = new List<Product>
        {
            new() { Id = mainId, Name = "Ana", Price = 100, CurrentStock = 2, ParentProductId = null },
            new() { Id = Guid.NewGuid(), Name = "Varyant", Price = 50, CurrentStock = 5, ParentProductId = mainId }
        };

        var productRepo = new Mock<IProductRepository>();
        productRepo.Setup(r => r.GetAllAsync()).ReturnsAsync(products);

        var customerRepo = new Mock<ICustomerRepository>();
        customerRepo.Setup(r => r.GetAllAsync()).ReturnsAsync(new List<Customer>());

        var movementRepo = new Mock<IStockMovementRepository>();

        var service = new DashboardService(productRepo.Object, customerRepo.Object, movementRepo.Object);
        var kpis = await service.GetKpisAsync();

        Assert.Equal(1, kpis.TotalProducts);
        Assert.Equal(250, kpis.TotalStockValue);
    }

    [Fact]
    public async Task GetKpisAsync_StandaloneProduct_UsesMainProductStockValue()
    {
        var products = new List<Product>
        {
            new() { Id = Guid.NewGuid(), Name = "Tekil", Price = 100, CurrentStock = 3, ParentProductId = null }
        };

        var productRepo = new Mock<IProductRepository>();
        productRepo.Setup(r => r.GetAllAsync()).ReturnsAsync(products);

        var customerRepo = new Mock<ICustomerRepository>();
        customerRepo.Setup(r => r.GetAllAsync()).ReturnsAsync(new List<Customer>());

        var movementRepo = new Mock<IStockMovementRepository>();

        var service = new DashboardService(productRepo.Object, customerRepo.Object, movementRepo.Object);
        var kpis = await service.GetKpisAsync();

        Assert.Equal(1, kpis.TotalProducts);
        Assert.Equal(300, kpis.TotalStockValue);
    }
}
