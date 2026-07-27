using MiniERP.Application.Common.Interfaces;
using MiniERP.Application.DTOs.Planning;
using MiniERP.Application.Services;
using MiniERP.Application.Services.Interfaces;
using MiniERP.Domain.Entities;
using MiniERP.Domain.Enums;
using Moq;

namespace MiniERP.Tests.Services;

public class PlanningServiceTests
{
    private readonly Mock<ISalesOrderRepository> _orderRepo = new();
    private readonly Mock<IProductRepository> _productRepo = new();
    private readonly Mock<IBomRepository> _bomRepo = new();
    private readonly Mock<IProductStockRepository> _stockRepo = new();
    private readonly Mock<IWarehouseService> _warehouses = new();
    private readonly Guid _warehouseId = Guid.Parse("11111111-1111-1111-1111-111111111111");

    private PlanningService CreateService()
    {
        _warehouses.Setup(w => w.ResolveWarehouseIdAsync(It.IsAny<Guid?>())).ReturnsAsync(_warehouseId);
        _warehouses.Setup(w => w.GetByIdAsync(_warehouseId)).ReturnsAsync(
            new MiniERP.Application.DTOs.Warehouse.WarehouseDto
            {
                Id = _warehouseId,
                Code = "ANA",
                Name = "Ana Depo",
                IsDefault = true,
                IsActive = true
            });
        return new(
            _orderRepo.Object,
            _productRepo.Object,
            _bomRepo.Object,
            _stockRepo.Object,
            _warehouses.Object);
    }

    [Fact]
    public async Task GetSuggestionsAsync_DraftShortageWithBom_SuggestsProduceAndPurchaseComponents()
    {
        var fgId = Guid.NewGuid();
        var rawId = Guid.NewGuid();
        var orderId = Guid.NewGuid();
        var fg = new Product
        {
            Id = fgId,
            Name = "Mamül",
            Sku = "FG-1",
            ProductType = ProductType.Finished
        };
        var raw = new Product
        {
            Id = rawId,
            Name = "Hammadde",
            Sku = "RM-1",
            ProductType = ProductType.RawMaterial
        };
        var opId = Guid.NewGuid();

        _orderRepo.Setup(r => r.GetAllAsync()).ReturnsAsync(new List<SalesOrder>
        {
            new()
            {
                Id = orderId,
                OrderNumber = "SIP-1",
                Status = SalesOrderStatus.Draft,
                WarehouseId = _warehouseId,
                Lines =
                {
                    new SalesOrderLine
                    {
                        ProductId = fgId,
                        Quantity = 10,
                        Product = fg
                    }
                }
            }
        });

        _stockRepo.Setup(r => r.GetAsync(fgId, _warehouseId)).ReturnsAsync(new ProductStock
        {
            ProductId = fgId,
            WarehouseId = _warehouseId,
            Quantity = 2,
            ReservedQuantity = 0
        });
        _stockRepo.Setup(r => r.GetAsync(rawId, _warehouseId)).ReturnsAsync(new ProductStock
        {
            ProductId = rawId,
            WarehouseId = _warehouseId,
            Quantity = 0,
            ReservedQuantity = 0
        });

        _bomRepo.Setup(r => r.GetByProductIdAsync(fgId)).ReturnsAsync(new Bom
        {
            ProductId = fgId,
            Lines =
            {
                new BomLine
                {
                    ComponentProductId = rawId,
                    ComponentProduct = raw,
                    Quantity = 2
                }
            },
            Operations =
            {
                new BomOperation { OperationId = opId, Sequence = 1 }
            }
        });
        _bomRepo.Setup(r => r.GetByProductIdAsync(rawId)).ReturnsAsync((Bom?)null);
        _productRepo.Setup(r => r.GetByIdAsync(rawId)).ReturnsAsync(raw);

        var result = await CreateService().GetSuggestionsAsync();

        Assert.Equal(1, result.SalesOrderCount);
        var produce = result.Suggestions.Single(s => s.Action == PlanningAction.Produce);
        Assert.Equal(fgId, produce.ProductId);
        Assert.Equal(8, produce.Quantity);

        var purchase = result.Suggestions.Single(s => s.Action == PlanningAction.Purchase);
        Assert.Equal(rawId, purchase.ProductId);
        Assert.Equal(16, purchase.Quantity); // 8 * 2
        Assert.Equal(fgId, purchase.ParentProductId);
    }

    [Fact]
    public async Task GetSuggestionsAsync_NoBom_SuggestsPurchaseOnly()
    {
        var productId = Guid.NewGuid();
        var product = new Product
        {
            Id = productId,
            Name = "Ticari",
            Sku = "T-1",
            ProductType = ProductType.Finished
        };

        _orderRepo.Setup(r => r.GetAllAsync()).ReturnsAsync(new List<SalesOrder>
        {
            new()
            {
                Status = SalesOrderStatus.Draft,
                Lines =
                {
                    new SalesOrderLine { ProductId = productId, Quantity = 5, Product = product }
                }
            }
        });
        _stockRepo.Setup(r => r.GetAsync(productId, _warehouseId)).ReturnsAsync((ProductStock?)null);
        _bomRepo.Setup(r => r.GetByProductIdAsync(productId)).ReturnsAsync((Bom?)null);

        var result = await CreateService().GetSuggestionsAsync();

        Assert.Single(result.Suggestions);
        Assert.Equal(PlanningAction.Purchase, result.Suggestions[0].Action);
        Assert.Equal(5, result.Suggestions[0].Quantity);
    }

    [Fact]
    public async Task GetSuggestionsAsync_SufficientStock_Empty()
    {
        var productId = Guid.NewGuid();
        var product = new Product { Id = productId, Name = "X", Sku = "X", ProductType = ProductType.Finished };

        _orderRepo.Setup(r => r.GetAllAsync()).ReturnsAsync(new List<SalesOrder>
        {
            new()
            {
                Status = SalesOrderStatus.Draft,
                Lines =
                {
                    new SalesOrderLine { ProductId = productId, Quantity = 3, Product = product }
                }
            }
        });
        _stockRepo.Setup(r => r.GetAsync(productId, _warehouseId)).ReturnsAsync(new ProductStock
        {
            ProductId = productId,
            WarehouseId = _warehouseId,
            Quantity = 10,
            ReservedQuantity = 0
        });

        var result = await CreateService().GetSuggestionsAsync();
        Assert.Empty(result.Suggestions);
    }
}
