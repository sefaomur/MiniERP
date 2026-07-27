using MiniERP.Application.Services.Interfaces;
using MiniERP.Application.Common.Exceptions;
using MiniERP.Application.Common.Interfaces;
using MiniERP.Application.DTOs.ProductionOrder;
using MiniERP.Application.Services;
using MiniERP.Domain.Entities;
using MiniERP.Domain.Enums;
using Moq;

namespace MiniERP.Tests.Services;

public class ProductionOrderServiceTests
{
    private readonly Mock<IProductionOrderRepository> _orderRepo = new();
    private readonly Mock<IProductRepository> _productRepo = new();
    private readonly Mock<IBomRepository> _bomRepo = new();
    private readonly Mock<ISalesOrderRepository> _salesOrderRepo = new();
    private readonly Mock<IStockMovementRepository> _movementRepo = new();
    private readonly Mock<ILotStockService> _lotStock = new();
    private readonly Mock<IDocumentNumberService> _docNumbers = new();
    private readonly Mock<IAuditService> _audit = new();
    private readonly Mock<IWarehouseService> _warehouses = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();

    private ProductionOrderService CreateService()
    {
        _lotStock.Setup(s => s.ApplyEntryAsync(It.IsAny<Product>(), It.IsAny<StockMovement>(), It.IsAny<string?>(), It.IsAny<DateTime?>()))
            .Callback<Product, StockMovement, string?, DateTime?>((p, m, _, _) => p.CurrentStock += m.Quantity)
            .Returns(Task.CompletedTask);
        _lotStock.Setup(s => s.ApplyIssueAsync(It.IsAny<Product>(), It.IsAny<StockMovement>(), It.IsAny<string?>(), It.IsAny<bool>()))
            .Callback<Product, StockMovement, string?, bool>((p, m, _, _) =>
            {
                if (p.CurrentStock < m.Quantity)
                    throw new BusinessRuleException($"Yetersiz bileşen stoku: {p.Name}");
                p.CurrentStock -= m.Quantity;
            })
            .Returns(Task.CompletedTask);
        _docNumbers.Setup(d => d.NextAsync(It.IsAny<string>()))
            .ReturnsAsync((string t) => $"{t}-2026-000001");
        _audit.Setup(a => a.LogAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<Guid?>(), It.IsAny<string?>(), It.IsAny<string>()))
            .Returns(Task.CompletedTask);
        _warehouses.Setup(w => w.ResolveWarehouseIdAsync(It.IsAny<Guid?>()))
            .ReturnsAsync(Guid.Parse("11111111-1111-1111-1111-111111111111"));

        return new(
            _orderRepo.Object,
            _productRepo.Object,
            _bomRepo.Object,
            _salesOrderRepo.Object,
            _movementRepo.Object,
            _lotStock.Object,
            _docNumbers.Object,
            _audit.Object,
            _warehouses.Object,
            _unitOfWork.Object);
    }

    private static Bom CreateBomWithOps(Guid productId, Guid componentId, Product component)
    {
        var op1Id = Guid.NewGuid();
        var op2Id = Guid.NewGuid();
        return new Bom
        {
            ProductId = productId,
            Lines =
            {
                new BomLine
                {
                    ComponentProductId = componentId,
                    ComponentProduct = component,
                    Quantity = 4
                }
            },
            Operations =
            {
                new BomOperation
                {
                    OperationId = op1Id,
                    Sequence = 1,
                    DurationMinutes = 10,
                    Operation = new Operation { Id = op1Id, Name = "Montaj" }
                },
                new BomOperation
                {
                    OperationId = op2Id,
                    Sequence = 2,
                    DurationMinutes = 5,
                    Operation = new Operation { Id = op2Id, Name = "Sevkiyat" }
                }
            }
        };
    }

    [Fact]
    public async Task CreateAsync_SnapshotsBomLinesAndOperations()
    {
        var productId = Guid.NewGuid();
        var componentId = Guid.NewGuid();
        var product = new Product
        {
            Id = productId,
            Name = "Ekran",
            Sku = "E1",
            ProductType = ProductType.Finished,
            Price = 100
        };
        var component = new Product { Id = componentId, Name = "Panel", CurrentStock = 50 };

        _productRepo.Setup(r => r.GetByIdAsync(productId)).ReturnsAsync(product);
        _bomRepo.Setup(r => r.GetByProductIdAsync(productId)).ReturnsAsync(CreateBomWithOps(productId, componentId, component));
        _unitOfWork.Setup(u => u.SaveChangesAsync(default)).ReturnsAsync(1);

        ProductionOrder? captured = null;
        _orderRepo.Setup(r => r.AddAsync(It.IsAny<ProductionOrder>()))
            .Callback<ProductionOrder>(o =>
            {
                captured = o;
                o.Id = Guid.NewGuid();
                o.Product = product;
                foreach (var op in o.Operations)
                    op.Id = Guid.NewGuid();
            })
            .Returns(Task.CompletedTask);
        _orderRepo.Setup(r => r.GetByIdAsync(It.IsAny<Guid>()))
            .ReturnsAsync(() => captured);

        var result = await CreateService().CreateAsync(new CreateProductionOrderDto
        {
            ProductId = productId,
            Quantity = 30
        });

        Assert.NotNull(captured);
        Assert.Equal(2, captured!.Operations.Count);
        Assert.All(captured.Operations, o => Assert.Equal(0, o.CompletedQuantity));
        Assert.Equal(30, result.Quantity);
        Assert.Equal(30, result.Operations.First().MaxCompletableQuantity);
    }

    [Fact]
    public async Task CompleteOperationAsync_PartialFirstOp_NoStock()
    {
        var orderId = Guid.NewGuid();
        var op1Id = Guid.NewGuid();
        var op2Id = Guid.NewGuid();
        var order = new ProductionOrder
        {
            Id = orderId,
            Quantity = 30,
            Status = ProductionOrderStatus.Released,
            Product = new Product { Name = "Ekran", Sku = "E1" },
            Operations =
            {
                new ProductionOrderOperation
                {
                    Id = op1Id,
                    Sequence = 1,
                    OperationName = "Montaj",
                    CompletedQuantity = 0,
                    Status = ProductionOrderOperationStatus.Pending
                },
                new ProductionOrderOperation
                {
                    Id = op2Id,
                    Sequence = 2,
                    OperationName = "Sevkiyat",
                    CompletedQuantity = 0,
                    Status = ProductionOrderOperationStatus.Pending
                }
            },
            Lines = { new ProductionOrderLine { ComponentProductId = Guid.NewGuid(), RequiredQuantity = 120, QuantityPerUnit = 4 } }
        };

        _orderRepo.Setup(r => r.GetByIdAsync(orderId)).ReturnsAsync(order);
        _unitOfWork.Setup(u => u.SaveChangesAsync(default)).ReturnsAsync(1);

        var result = await CreateService().CompleteOperationAsync(
            orderId, op1Id, new CompleteProductionOperationDto { Quantity = 30 });

        Assert.Equal(30, order.Operations.First(o => o.Id == op1Id).CompletedQuantity);
        Assert.Equal(ProductionOrderOperationStatus.Completed, order.Operations.First(o => o.Id == op1Id).Status);
        Assert.Equal(ProductionOrderStatus.InProgress, order.Status);
        Assert.Equal(30, result.Operations.First(o => o.Id == op2Id).MaxCompletableQuantity);
        _movementRepo.Verify(r => r.AddAsync(It.IsAny<StockMovement>()), Times.Never);
    }

    [Fact]
    public async Task CompleteOperationAsync_PartialLastOp_AppliesStockForDelta()
    {
        var orderId = Guid.NewGuid();
        var productId = Guid.NewGuid();
        var componentId = Guid.NewGuid();
        var op1Id = Guid.NewGuid();
        var op2Id = Guid.NewGuid();
        var finished = new Product { Id = productId, Name = "Ekran", CurrentStock = 0, Price = 100 };
        var component = new Product { Id = componentId, Name = "Panel", CurrentStock = 200, Price = 5 };
        var order = new ProductionOrder
        {
            Id = orderId,
            OrderNumber = "URE-1",
            ProductId = productId,
            Product = finished,
            Quantity = 30,
            Status = ProductionOrderStatus.InProgress,
            Lines =
            {
                new ProductionOrderLine
                {
                    ComponentProductId = componentId,
                    ComponentProductName = "Panel",
                    QuantityPerUnit = 4,
                    RequiredQuantity = 120
                }
            },
            Operations =
            {
                new ProductionOrderOperation
                {
                    Id = op1Id,
                    Sequence = 1,
                    OperationName = "Montaj",
                    CompletedQuantity = 30,
                    Status = ProductionOrderOperationStatus.Completed
                },
                new ProductionOrderOperation
                {
                    Id = op2Id,
                    Sequence = 2,
                    OperationName = "Sevkiyat",
                    CompletedQuantity = 0,
                    Status = ProductionOrderOperationStatus.Pending
                }
            }
        };

        _orderRepo.Setup(r => r.GetByIdAsync(orderId)).ReturnsAsync(order);
        _productRepo.Setup(r => r.GetByIdAsync(productId)).ReturnsAsync(finished);
        _productRepo.Setup(r => r.GetByIdAsync(componentId)).ReturnsAsync(component);
        _unitOfWork.Setup(u => u.SaveChangesAsync(default)).ReturnsAsync(1);

        var movements = new List<StockMovement>();
        _movementRepo.Setup(r => r.AddAsync(It.IsAny<StockMovement>()))
            .Callback<StockMovement>(m => movements.Add(m))
            .Returns(Task.CompletedTask);

        var result = await CreateService().CompleteOperationAsync(
            orderId, op2Id, new CompleteProductionOperationDto { Quantity = 10 });

        Assert.Equal(10, order.Operations.First(o => o.Id == op2Id).CompletedQuantity);
        Assert.Equal(ProductionOrderOperationStatus.InProgress, order.Operations.First(o => o.Id == op2Id).Status);
        Assert.Equal(ProductionOrderStatus.InProgress, order.Status);
        Assert.Equal(10, finished.CurrentStock);
        Assert.Equal(160, component.CurrentStock); // 200 - 40
        Assert.Equal(2, movements.Count);
        Assert.Contains(movements, m => m.Type == StockMovementType.Entry && m.Quantity == 10);
        Assert.Contains(movements, m => m.Type == StockMovementType.Issue && m.Quantity == 40);
        Assert.Equal(20, result.Operations.First(o => o.Id == op2Id).MaxCompletableQuantity);
        _unitOfWork.Verify(u => u.CommitTransactionAsync(default), Times.Once);
    }

    [Fact]
    public async Task CompleteOperationAsync_ExceedsPreviousOp_Throws()
    {
        var orderId = Guid.NewGuid();
        var op1Id = Guid.NewGuid();
        var op2Id = Guid.NewGuid();
        var order = new ProductionOrder
        {
            Id = orderId,
            Quantity = 30,
            Status = ProductionOrderStatus.InProgress,
            Operations =
            {
                new ProductionOrderOperation
                {
                    Id = op1Id,
                    Sequence = 1,
                    CompletedQuantity = 10,
                    Status = ProductionOrderOperationStatus.InProgress
                },
                new ProductionOrderOperation
                {
                    Id = op2Id,
                    Sequence = 2,
                    CompletedQuantity = 0,
                    Status = ProductionOrderOperationStatus.Pending
                }
            }
        };

        _orderRepo.Setup(r => r.GetByIdAsync(orderId)).ReturnsAsync(order);

        await Assert.ThrowsAsync<BusinessRuleException>(() =>
            CreateService().CompleteOperationAsync(
                orderId, op2Id, new CompleteProductionOperationDto { Quantity = 15 }));
    }

    [Fact]
    public async Task CompleteOperationAsync_LastOpReachesOrderQty_CompletesOrder()
    {
        var orderId = Guid.NewGuid();
        var productId = Guid.NewGuid();
        var componentId = Guid.NewGuid();
        var opId = Guid.NewGuid();
        var finished = new Product { Id = productId, CurrentStock = 5, Price = 10 };
        var component = new Product { Id = componentId, CurrentStock = 100, Price = 1 };
        var order = new ProductionOrder
        {
            Id = orderId,
            OrderNumber = "URE-2",
            ProductId = productId,
            Quantity = 5,
            Status = ProductionOrderStatus.Released,
            Lines =
            {
                new ProductionOrderLine
                {
                    ComponentProductId = componentId,
                    ComponentProductName = "X",
                    QuantityPerUnit = 2,
                    RequiredQuantity = 10
                }
            },
            Operations =
            {
                new ProductionOrderOperation
                {
                    Id = opId,
                    Sequence = 1,
                    CompletedQuantity = 3,
                    Status = ProductionOrderOperationStatus.InProgress
                }
            }
        };

        _orderRepo.Setup(r => r.GetByIdAsync(orderId)).ReturnsAsync(order);
        _productRepo.Setup(r => r.GetByIdAsync(productId)).ReturnsAsync(finished);
        _productRepo.Setup(r => r.GetByIdAsync(componentId)).ReturnsAsync(component);
        _unitOfWork.Setup(u => u.SaveChangesAsync(default)).ReturnsAsync(1);
        _movementRepo.Setup(r => r.AddAsync(It.IsAny<StockMovement>())).Returns(Task.CompletedTask);

        var result = await CreateService().CompleteOperationAsync(
            orderId, opId, new CompleteProductionOperationDto { Quantity = 2 });

        Assert.Equal(5, order.Operations.First().CompletedQuantity);
        Assert.Equal(ProductionOrderStatus.Completed, result.Status);
        Assert.Equal(7, finished.CurrentStock);
        Assert.Equal(96, component.CurrentStock);
    }

    [Fact]
    public async Task CreateAsync_NoOperations_Throws()
    {
        var productId = Guid.NewGuid();
        _productRepo.Setup(r => r.GetByIdAsync(productId)).ReturnsAsync(new Product
        {
            Id = productId,
            ProductType = ProductType.Finished
        });
        _bomRepo.Setup(r => r.GetByProductIdAsync(productId)).ReturnsAsync(new Bom
        {
            ProductId = productId,
            Lines = { new BomLine { ComponentProductId = Guid.NewGuid(), Quantity = 1 } }
        });

        await Assert.ThrowsAsync<BusinessRuleException>(() =>
            CreateService().CreateAsync(new CreateProductionOrderDto { ProductId = productId, Quantity = 1 }));
    }

    [Fact]
    public async Task ReleaseAsync_DraftToReleased()
    {
        var orderId = Guid.NewGuid();
        var order = new ProductionOrder
        {
            Id = orderId,
            Status = ProductionOrderStatus.Draft,
            Product = new Product { Name = "Ekran", Sku = "E1" },
            Operations =
            {
                new ProductionOrderOperation { Id = Guid.NewGuid(), Sequence = 1 }
            }
        };
        _orderRepo.Setup(r => r.GetByIdAsync(orderId)).ReturnsAsync(order);
        _unitOfWork.Setup(u => u.SaveChangesAsync(default)).ReturnsAsync(1);

        var result = await CreateService().ReleaseAsync(orderId);
        Assert.Equal(ProductionOrderStatus.Released, result.Status);
    }
}
