using MiniERP.Application.Common.Exceptions;
using MiniERP.Application.Common.Interfaces;
using MiniERP.Application.DTOs.Bom;
using MiniERP.Application.Services;
using MiniERP.Domain.Entities;
using MiniERP.Domain.Enums;
using Moq;

namespace MiniERP.Tests.Services;

public class BomServiceTests
{
    private readonly Mock<IBomRepository> _bomRepo = new();
    private readonly Mock<IProductRepository> _productRepo = new();
    private readonly Mock<IOperationRepository> _operationRepo = new();
    private readonly Mock<IWorkCenterRepository> _workCenterRepo = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();

    private BomService CreateService() =>
        new(_bomRepo.Object, _productRepo.Object, _operationRepo.Object, _workCenterRepo.Object, _unitOfWork.Object);

    [Fact]
    public async Task UpsertAsync_FinishedProduct_CreatesBom()
    {
        var productId = Guid.NewGuid();
        var componentId = Guid.NewGuid();
        var product = new Product { Id = productId, Name = "Mamül", ProductType = ProductType.Finished };
        var component = new Product { Id = componentId, Name = "Hammadde", Sku = "HM-1", ProductType = ProductType.RawMaterial };

        _productRepo.Setup(r => r.GetByIdAsync(productId)).ReturnsAsync(product);
        _productRepo.Setup(r => r.GetByIdAsync(componentId)).ReturnsAsync(component);
        _bomRepo.Setup(r => r.GetByProductIdAsync(productId)).ReturnsAsync((Bom?)null);
        _unitOfWork.Setup(u => u.SaveChangesAsync(default)).ReturnsAsync(1);

        Bom? saved = null;
        _bomRepo.Setup(r => r.AddAsync(It.IsAny<Bom>()))
            .Callback<Bom>(b =>
            {
                saved = b;
                b.Product = product;
                b.Lines.First().ComponentProduct = component;
            })
            .Returns(Task.CompletedTask);

        _bomRepo.SetupSequence(r => r.GetByProductIdAsync(productId))
            .ReturnsAsync((Bom?)null)
            .ReturnsAsync(() => saved!);

        var service = CreateService();
        var result = await service.UpsertAsync(productId, new UpsertBomDto
        {
            Lines = [new UpsertBomLineDto { ComponentProductId = componentId, Quantity = 2 }]
        });

        Assert.NotNull(saved);
        Assert.Single(saved!.Lines);
        Assert.Equal(2, result.Lines.Single().Quantity);
        _unitOfWork.Verify(u => u.CommitTransactionAsync(default), Times.Once);
    }

    [Fact]
    public async Task UpsertAsync_WithOperations_StoresSequenceAndDuration()
    {
        var productId = Guid.NewGuid();
        var componentId = Guid.NewGuid();
        var opId = Guid.NewGuid();
        var product = new Product { Id = productId, Name = "Mamül", ProductType = ProductType.Finished };
        var component = new Product { Id = componentId, Name = "HM", Sku = "HM", ProductType = ProductType.RawMaterial };
        var operation = new Operation { Id = opId, Name = "Montaj", IsActive = true };

        _productRepo.Setup(r => r.GetByIdAsync(productId)).ReturnsAsync(product);
        _productRepo.Setup(r => r.GetByIdAsync(componentId)).ReturnsAsync(component);
        _operationRepo.Setup(r => r.GetByIdAsync(opId)).ReturnsAsync(operation);
        _unitOfWork.Setup(u => u.SaveChangesAsync(default)).ReturnsAsync(1);

        Bom? saved = null;
        _bomRepo.Setup(r => r.AddAsync(It.IsAny<Bom>()))
            .Callback<Bom>(b =>
            {
                saved = b;
                b.Product = product;
                b.Lines.First().ComponentProduct = component;
                b.Operations.First().Operation = operation;
            })
            .Returns(Task.CompletedTask);

        _bomRepo.SetupSequence(r => r.GetByProductIdAsync(productId))
            .ReturnsAsync((Bom?)null)
            .ReturnsAsync(() => saved!);

        var service = CreateService();
        var result = await service.UpsertAsync(productId, new UpsertBomDto
        {
            Lines = [new UpsertBomLineDto { ComponentProductId = componentId, Quantity = 1 }],
            Operations =
            [
                new UpsertBomOperationDto { OperationId = opId, Sequence = 5, DurationMinutes = 30 }
            ]
        });

        Assert.Single(saved!.Operations);
        Assert.Equal(1, saved.Operations.First().Sequence);
        Assert.Equal(30, result.TotalDurationMinutes);
        Assert.Equal("Montaj", result.Operations.Single().OperationName);
    }

    [Fact]
    public async Task UpsertAsync_DuplicateOperation_Throws()
    {
        var productId = Guid.NewGuid();
        var componentId = Guid.NewGuid();
        var opId = Guid.NewGuid();

        _productRepo.Setup(r => r.GetByIdAsync(productId)).ReturnsAsync(new Product
        {
            Id = productId,
            ProductType = ProductType.Finished
        });
        _productRepo.Setup(r => r.GetByIdAsync(componentId)).ReturnsAsync(new Product
        {
            Id = componentId,
            Name = "HM",
            ProductType = ProductType.RawMaterial
        });

        var service = CreateService();
        await Assert.ThrowsAsync<BusinessRuleException>(() => service.UpsertAsync(productId, new UpsertBomDto
        {
            Lines = [new UpsertBomLineDto { ComponentProductId = componentId, Quantity = 1 }],
            Operations =
            [
                new UpsertBomOperationDto { OperationId = opId, Sequence = 1, DurationMinutes = 10 },
                new UpsertBomOperationDto { OperationId = opId, Sequence = 2, DurationMinutes = 20 }
            ]
        }));
    }

    [Fact]
    public async Task UpsertAsync_ZeroDuration_Throws()
    {
        var productId = Guid.NewGuid();
        var componentId = Guid.NewGuid();
        var opId = Guid.NewGuid();

        _productRepo.Setup(r => r.GetByIdAsync(productId)).ReturnsAsync(new Product
        {
            Id = productId,
            ProductType = ProductType.Finished
        });
        _productRepo.Setup(r => r.GetByIdAsync(componentId)).ReturnsAsync(new Product
        {
            Id = componentId,
            Name = "HM",
            ProductType = ProductType.RawMaterial
        });
        _operationRepo.Setup(r => r.GetByIdAsync(opId)).ReturnsAsync(new Operation
        {
            Id = opId,
            Name = "Kaynak",
            IsActive = true
        });

        var service = CreateService();
        await Assert.ThrowsAsync<BusinessRuleException>(() => service.UpsertAsync(productId, new UpsertBomDto
        {
            Lines = [new UpsertBomLineDto { ComponentProductId = componentId, Quantity = 1 }],
            Operations =
            [
                new UpsertBomOperationDto { OperationId = opId, Sequence = 1, DurationMinutes = 0 }
            ]
        }));
    }

    [Fact]
    public async Task UpsertAsync_RawMaterialParent_Throws()
    {
        var productId = Guid.NewGuid();
        _productRepo.Setup(r => r.GetByIdAsync(productId)).ReturnsAsync(new Product
        {
            Id = productId,
            ProductType = ProductType.RawMaterial
        });

        var service = CreateService();
        await Assert.ThrowsAsync<BusinessRuleException>(() => service.UpsertAsync(productId, new UpsertBomDto
        {
            Lines = [new UpsertBomLineDto { ComponentProductId = Guid.NewGuid(), Quantity = 1 }]
        }));
    }

    [Fact]
    public async Task UpsertAsync_FinishedComponent_Throws()
    {
        var productId = Guid.NewGuid();
        var componentId = Guid.NewGuid();
        _productRepo.Setup(r => r.GetByIdAsync(productId)).ReturnsAsync(new Product
        {
            Id = productId,
            ProductType = ProductType.Finished
        });
        _productRepo.Setup(r => r.GetByIdAsync(componentId)).ReturnsAsync(new Product
        {
            Id = componentId,
            Name = "Başka mamül",
            ProductType = ProductType.Finished
        });

        var service = CreateService();
        await Assert.ThrowsAsync<BusinessRuleException>(() => service.UpsertAsync(productId, new UpsertBomDto
        {
            Lines = [new UpsertBomLineDto { ComponentProductId = componentId, Quantity = 1 }]
        }));
    }

    [Fact]
    public async Task UpsertAsync_CircularBom_Throws()
    {
        var productId = Guid.NewGuid();
        var componentId = Guid.NewGuid();
        _productRepo.Setup(r => r.GetByIdAsync(productId)).ReturnsAsync(new Product
        {
            Id = productId,
            Name = "P",
            ProductType = ProductType.SemiFinished
        });
        _productRepo.Setup(r => r.GetByIdAsync(componentId)).ReturnsAsync(new Product
        {
            Id = componentId,
            Name = "C",
            ProductType = ProductType.SemiFinished
        });

        _bomRepo.Setup(r => r.GetByProductIdAsync(componentId)).ReturnsAsync(new Bom
        {
            ProductId = componentId,
            Lines =
            {
                new BomLine { ComponentProductId = productId, Quantity = 1 }
            }
        });

        var service = CreateService();
        await Assert.ThrowsAsync<BusinessRuleException>(() => service.UpsertAsync(productId, new UpsertBomDto
        {
            Lines = [new UpsertBomLineDto { ComponentProductId = componentId, Quantity = 1 }]
        }));
    }

    [Fact]
    public async Task UpsertAsync_DuplicateComponent_Throws()
    {
        var productId = Guid.NewGuid();
        var componentId = Guid.NewGuid();
        _productRepo.Setup(r => r.GetByIdAsync(productId)).ReturnsAsync(new Product
        {
            Id = productId,
            ProductType = ProductType.Finished
        });

        var service = CreateService();
        await Assert.ThrowsAsync<BusinessRuleException>(() => service.UpsertAsync(productId, new UpsertBomDto
        {
            Lines =
            [
                new UpsertBomLineDto { ComponentProductId = componentId, Quantity = 1 },
                new UpsertBomLineDto { ComponentProductId = componentId, Quantity = 2 }
            ]
        }));
    }
}
