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
    private readonly Mock<IPurchaseOrderRepository> _purchaseOrderRepo = new();
    private readonly Mock<IProductionOrderRepository> _productionOrderRepo = new();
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
        _purchaseOrderRepo.Setup(r => r.GetAllAsync()).ReturnsAsync(new List<PurchaseOrder>());
        _productionOrderRepo.Setup(r => r.GetAllAsync()).ReturnsAsync(new List<ProductionOrder>());
        return new(
            _orderRepo.Object,
            _productRepo.Object,
            _bomRepo.Object,
            _stockRepo.Object,
            _purchaseOrderRepo.Object,
            _productionOrderRepo.Object,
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

    [Fact]
    public async Task GetSuggestionsAsync_OpenPurchaseOrderCoversShortage_NoSuggestion()
    {
        var productId = Guid.NewGuid();
        var product = new Product { Id = productId, Name = "Ticari", Sku = "T-1", ProductType = ProductType.Finished };
        var service = CreateService();

        _orderRepo.Setup(r => r.GetAllAsync()).ReturnsAsync(new List<SalesOrder>
        {
            new()
            {
                Status = SalesOrderStatus.Draft,
                Lines = { new SalesOrderLine { ProductId = productId, Quantity = 5, Product = product } }
            }
        });
        _stockRepo.Setup(r => r.GetAsync(productId, _warehouseId)).ReturnsAsync((ProductStock?)null);
        _bomRepo.Setup(r => r.GetByProductIdAsync(productId)).ReturnsAsync((Bom?)null);
        _purchaseOrderRepo.Setup(r => r.GetAllAsync()).ReturnsAsync(new List<PurchaseOrder>
        {
            new()
            {
                Status = PurchaseOrderStatus.Confirmed,
                WarehouseId = _warehouseId,
                Lines = { new PurchaseOrderLine { ProductId = productId, Quantity = 5, ReceivedQuantity = 0 } }
            }
        });

        var result = await service.GetSuggestionsAsync();

        Assert.Empty(result.Suggestions);
    }

    [Fact]
    public async Task GetSuggestionsAsync_PartialPurchaseOrder_SuggestsOnlyUncoveredQuantity()
    {
        var productId = Guid.NewGuid();
        var product = new Product { Id = productId, Name = "Ticari", Sku = "T-1", ProductType = ProductType.Finished };
        var service = CreateService();

        _orderRepo.Setup(r => r.GetAllAsync()).ReturnsAsync(new List<SalesOrder>
        {
            new()
            {
                Status = SalesOrderStatus.Confirmed,
                Lines = { new SalesOrderLine { ProductId = productId, Quantity = 10, Product = product } }
            }
        });
        _stockRepo.Setup(r => r.GetAsync(productId, _warehouseId)).ReturnsAsync((ProductStock?)null);
        _bomRepo.Setup(r => r.GetByProductIdAsync(productId)).ReturnsAsync((Bom?)null);
        _purchaseOrderRepo.Setup(r => r.GetAllAsync()).ReturnsAsync(new List<PurchaseOrder>
        {
            new()
            {
                Status = PurchaseOrderStatus.PartiallyReceived,
                WarehouseId = _warehouseId,
                Lines = { new PurchaseOrderLine { ProductId = productId, Quantity = 6, ReceivedQuantity = 2 } }
            }
        });

        var result = await service.GetSuggestionsAsync();

        var suggestion = Assert.Single(result.Suggestions);
        Assert.Equal(6, suggestion.Quantity); // 10 ihtiyaç − 4 yolda
        Assert.Equal(4, suggestion.IncomingQty);
    }

    [Fact]
    public async Task GetSuggestionsAsync_OpenProductionOrderCountsAsSupply()
    {
        var fgId = Guid.NewGuid();
        var fg = new Product { Id = fgId, Name = "Mamül", Sku = "FG-1", ProductType = ProductType.Finished };
        var service = CreateService();

        _orderRepo.Setup(r => r.GetAllAsync()).ReturnsAsync(new List<SalesOrder>
        {
            new()
            {
                Status = SalesOrderStatus.Draft,
                Lines = { new SalesOrderLine { ProductId = fgId, Quantity = 8, Product = fg } }
            }
        });
        _stockRepo.Setup(r => r.GetAsync(fgId, _warehouseId)).ReturnsAsync((ProductStock?)null);
        _bomRepo.Setup(r => r.GetByProductIdAsync(fgId)).ReturnsAsync((Bom?)null);
        _productionOrderRepo.Setup(r => r.GetAllAsync()).ReturnsAsync(new List<ProductionOrder>
        {
            new() { ProductId = fgId, Quantity = 8, Status = ProductionOrderStatus.Released }
        });

        var result = await service.GetSuggestionsAsync();

        Assert.Empty(result.Suggestions);
    }

    [Fact]
    public async Task GetSuggestionsAsync_CompletedProductionOrderIsNotSupply()
    {
        var fgId = Guid.NewGuid();
        var fg = new Product { Id = fgId, Name = "Mamül", Sku = "FG-1", ProductType = ProductType.Finished };
        var service = CreateService();

        _orderRepo.Setup(r => r.GetAllAsync()).ReturnsAsync(new List<SalesOrder>
        {
            new()
            {
                Status = SalesOrderStatus.Draft,
                Lines = { new SalesOrderLine { ProductId = fgId, Quantity = 8, Product = fg } }
            }
        });
        _stockRepo.Setup(r => r.GetAsync(fgId, _warehouseId)).ReturnsAsync((ProductStock?)null);
        _bomRepo.Setup(r => r.GetByProductIdAsync(fgId)).ReturnsAsync((Bom?)null);
        _productionOrderRepo.Setup(r => r.GetAllAsync()).ReturnsAsync(new List<ProductionOrder>
        {
            new() { ProductId = fgId, Quantity = 8, Status = ProductionOrderStatus.Completed }
        });

        var result = await service.GetSuggestionsAsync();

        var suggestion = Assert.Single(result.Suggestions);
        Assert.Equal(8, suggestion.Quantity);
        Assert.Equal(0, suggestion.IncomingQty);
    }

    [Fact]
    public async Task GetSuggestionsAsync_IncomingSupplyIsNotDoubleCountedAcrossOrders()
    {
        var productId = Guid.NewGuid();
        var product = new Product { Id = productId, Name = "Ticari", Sku = "T-1", ProductType = ProductType.Finished };
        var service = CreateService();

        _orderRepo.Setup(r => r.GetAllAsync()).ReturnsAsync(new List<SalesOrder>
        {
            new()
            {
                Status = SalesOrderStatus.Draft,
                Lines = { new SalesOrderLine { ProductId = productId, Quantity = 5, Product = product } }
            },
            new()
            {
                Status = SalesOrderStatus.Confirmed,
                Lines = { new SalesOrderLine { ProductId = productId, Quantity = 5, Product = product } }
            }
        });
        _stockRepo.Setup(r => r.GetAsync(productId, _warehouseId)).ReturnsAsync((ProductStock?)null);
        _bomRepo.Setup(r => r.GetByProductIdAsync(productId)).ReturnsAsync((Bom?)null);
        _purchaseOrderRepo.Setup(r => r.GetAllAsync()).ReturnsAsync(new List<PurchaseOrder>
        {
            new()
            {
                Status = PurchaseOrderStatus.Confirmed,
                WarehouseId = _warehouseId,
                Lines = { new PurchaseOrderLine { ProductId = productId, Quantity = 5, ReceivedQuantity = 0 } }
            }
        });

        var result = await service.GetSuggestionsAsync();

        // Yoldaki 5 adet ilk siparişe mahsup edilir; ikinci sipariş için kalan 5 adet önerilir.
        var suggestion = Assert.Single(result.Suggestions);
        Assert.Equal(5, suggestion.Quantity);
        Assert.Equal(0, suggestion.IncomingQty);
    }

    [Fact]
    public async Task GetSuggestionsAsync_OpenProductionOrderComponentShortage_SuggestsPurchase()
    {
        var fgId = Guid.NewGuid();
        var rawId = Guid.NewGuid();
        var fg = new Product { Id = fgId, Name = "Mamül", Sku = "FG-1", ProductType = ProductType.Finished };
        var raw = new Product { Id = rawId, Name = "Hammadde", Sku = "RM-1", ProductType = ProductType.RawMaterial };
        var service = CreateService();

        _orderRepo.Setup(r => r.GetAllAsync()).ReturnsAsync(new List<SalesOrder>());
        _stockRepo.Setup(r => r.GetAsync(rawId, _warehouseId)).ReturnsAsync(new ProductStock
        {
            ProductId = rawId,
            WarehouseId = _warehouseId,
            Quantity = 2,
            ReservedQuantity = 0
        });
        _bomRepo.Setup(r => r.GetByProductIdAsync(rawId)).ReturnsAsync((Bom?)null);
        _productionOrderRepo.Setup(r => r.GetAllAsync()).ReturnsAsync(new List<ProductionOrder>
        {
            new()
            {
                ProductId = fgId,
                Product = fg,
                Quantity = 5,
                Status = ProductionOrderStatus.Released,
                Lines =
                {
                    new ProductionOrderLine
                    {
                        ComponentProductId = rawId,
                        ComponentProduct = raw,
                        QuantityPerUnit = 2,
                        RequiredQuantity = 10
                    }
                }
            }
        });

        var result = await service.GetSuggestionsAsync();

        var suggestion = Assert.Single(result.Suggestions);
        Assert.Equal(PlanningAction.Purchase, suggestion.Action);
        Assert.Equal(rawId, suggestion.ProductId);
        Assert.Equal(8, suggestion.Quantity); // 10 ihtiyaç − 2 stok
        Assert.Equal(fgId, suggestion.ParentProductId);
        Assert.Equal(1, suggestion.Depth);
    }

    [Fact]
    public async Task GetSuggestionsAsync_OpenProductionOrderWithEnoughComponents_NoSuggestion()
    {
        var fgId = Guid.NewGuid();
        var rawId = Guid.NewGuid();
        var fg = new Product { Id = fgId, Name = "Mamül", Sku = "FG-1", ProductType = ProductType.Finished };
        var raw = new Product { Id = rawId, Name = "Hammadde", Sku = "RM-1", ProductType = ProductType.RawMaterial };
        var service = CreateService();

        _orderRepo.Setup(r => r.GetAllAsync()).ReturnsAsync(new List<SalesOrder>());
        _stockRepo.Setup(r => r.GetAsync(rawId, _warehouseId)).ReturnsAsync(new ProductStock
        {
            ProductId = rawId,
            WarehouseId = _warehouseId,
            Quantity = 20,
            ReservedQuantity = 0
        });
        _productionOrderRepo.Setup(r => r.GetAllAsync()).ReturnsAsync(new List<ProductionOrder>
        {
            new()
            {
                ProductId = fgId,
                Product = fg,
                Quantity = 5,
                Status = ProductionOrderStatus.Draft,
                Lines =
                {
                    new ProductionOrderLine
                    {
                        ComponentProductId = rawId,
                        ComponentProduct = raw,
                        QuantityPerUnit = 2,
                        RequiredQuantity = 10
                    }
                }
            }
        });

        var result = await service.GetSuggestionsAsync();

        Assert.Empty(result.Suggestions);
    }

    [Fact]
    public async Task GetSuggestionsAsync_PartiallyCompletedProductionOrder_SuggestsOnlyRemainingComponents()
    {
        var fgId = Guid.NewGuid();
        var rawId = Guid.NewGuid();
        var fg = new Product { Id = fgId, Name = "Mamül", Sku = "FG-1", ProductType = ProductType.Finished };
        var raw = new Product { Id = rawId, Name = "Hammadde", Sku = "RM-1", ProductType = ProductType.RawMaterial };
        var service = CreateService();

        _orderRepo.Setup(r => r.GetAllAsync()).ReturnsAsync(new List<SalesOrder>());
        _stockRepo.Setup(r => r.GetAsync(rawId, _warehouseId)).ReturnsAsync((ProductStock?)null);
        _bomRepo.Setup(r => r.GetByProductIdAsync(rawId)).ReturnsAsync((Bom?)null);
        _productionOrderRepo.Setup(r => r.GetAllAsync()).ReturnsAsync(new List<ProductionOrder>
        {
            new()
            {
                ProductId = fgId,
                Product = fg,
                Quantity = 10,
                Status = ProductionOrderStatus.InProgress,
                Operations =
                {
                    new ProductionOrderOperation { Sequence = 1, CompletedQuantity = 4 }
                },
                Lines =
                {
                    new ProductionOrderLine
                    {
                        ComponentProductId = rawId,
                        ComponentProduct = raw,
                        QuantityPerUnit = 1,
                        RequiredQuantity = 10
                    }
                }
            }
        });

        var result = await service.GetSuggestionsAsync();

        var suggestion = Assert.Single(result.Suggestions);
        Assert.Equal(rawId, suggestion.ProductId);
        Assert.Equal(6, suggestion.Quantity); // 10 − 4 tamamlanan
    }

    [Fact]
    public async Task GetSuggestionsAsync_SalesCoveredByOpenMo_StillSuggestsComponentShortage()
    {
        var fgId = Guid.NewGuid();
        var rawId = Guid.NewGuid();
        var fg = new Product { Id = fgId, Name = "Mamül", Sku = "FG-1", ProductType = ProductType.Finished };
        var raw = new Product { Id = rawId, Name = "Hammadde", Sku = "RM-1", ProductType = ProductType.RawMaterial };
        var service = CreateService();

        _orderRepo.Setup(r => r.GetAllAsync()).ReturnsAsync(new List<SalesOrder>
        {
            new()
            {
                Status = SalesOrderStatus.Confirmed,
                Lines = { new SalesOrderLine { ProductId = fgId, Quantity = 5, Product = fg } }
            }
        });
        _stockRepo.Setup(r => r.GetAsync(fgId, _warehouseId)).ReturnsAsync((ProductStock?)null);
        _stockRepo.Setup(r => r.GetAsync(rawId, _warehouseId)).ReturnsAsync((ProductStock?)null);
        _bomRepo.Setup(r => r.GetByProductIdAsync(fgId)).ReturnsAsync(new Bom
        {
            ProductId = fgId,
            Lines = { new BomLine { ComponentProductId = rawId, ComponentProduct = raw, Quantity = 2 } },
            Operations = { new BomOperation { OperationId = Guid.NewGuid(), Sequence = 1 } }
        });
        _bomRepo.Setup(r => r.GetByProductIdAsync(rawId)).ReturnsAsync((Bom?)null);
        _productionOrderRepo.Setup(r => r.GetAllAsync()).ReturnsAsync(new List<ProductionOrder>
        {
            new()
            {
                ProductId = fgId,
                Product = fg,
                Quantity = 5,
                Status = ProductionOrderStatus.Released,
                Lines =
                {
                    new ProductionOrderLine
                    {
                        ComponentProductId = rawId,
                        ComponentProduct = raw,
                        QuantityPerUnit = 2,
                        RequiredQuantity = 10
                    }
                }
            }
        });

        var result = await service.GetSuggestionsAsync();

        // FG açık emirle karşılanır → Produce önerisi yok; hammadde eksiği kalır.
        var suggestion = Assert.Single(result.Suggestions);
        Assert.Equal(PlanningAction.Purchase, suggestion.Action);
        Assert.Equal(rawId, suggestion.ProductId);
        Assert.Equal(10, suggestion.Quantity);
        Assert.DoesNotContain(result.Suggestions, s => s.Action == PlanningAction.Produce);
    }

    [Fact]
    public async Task GetSuggestionsAsync_OpenMoConsumesAtpBeforeSalesShortage()
    {
        var fgId = Guid.NewGuid();
        var rawId = Guid.NewGuid();
        var fg = new Product { Id = fgId, Name = "Mamül", Sku = "FG-1", ProductType = ProductType.Finished };
        var raw = new Product { Id = rawId, Name = "Hammadde", Sku = "RM-1", ProductType = ProductType.RawMaterial };
        var service = CreateService();

        // Aynı hammaddeden 6 stok var; açık MO 4 çekecek, satış siparişi de aynı hammaddeden 5 istiyor.
        _orderRepo.Setup(r => r.GetAllAsync()).ReturnsAsync(new List<SalesOrder>
        {
            new()
            {
                Status = SalesOrderStatus.Draft,
                Lines = { new SalesOrderLine { ProductId = rawId, Quantity = 5, Product = raw } }
            }
        });
        _stockRepo.Setup(r => r.GetAsync(rawId, _warehouseId)).ReturnsAsync(new ProductStock
        {
            ProductId = rawId,
            WarehouseId = _warehouseId,
            Quantity = 6,
            ReservedQuantity = 0
        });
        _bomRepo.Setup(r => r.GetByProductIdAsync(rawId)).ReturnsAsync((Bom?)null);
        _productionOrderRepo.Setup(r => r.GetAllAsync()).ReturnsAsync(new List<ProductionOrder>
        {
            new()
            {
                ProductId = fgId,
                Product = fg,
                Quantity = 4,
                Status = ProductionOrderStatus.Released,
                Lines =
                {
                    new ProductionOrderLine
                    {
                        ComponentProductId = rawId,
                        ComponentProduct = raw,
                        QuantityPerUnit = 1,
                        RequiredQuantity = 4
                    }
                }
            }
        });

        var result = await service.GetSuggestionsAsync();

        // MO önce 4 alır → satış için 2 kalır → satış eksiği 3
        var suggestion = Assert.Single(result.Suggestions);
        Assert.Equal(rawId, suggestion.ProductId);
        Assert.Equal(3, suggestion.Quantity);
        Assert.Equal(PlanningAction.Purchase, suggestion.Action);
    }
}
