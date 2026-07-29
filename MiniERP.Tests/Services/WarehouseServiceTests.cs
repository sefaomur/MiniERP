using MiniERP.Application.Common.Exceptions;
using MiniERP.Application.Common.Interfaces;
using MiniERP.Application.DTOs.Warehouse;
using MiniERP.Application.Services;
using MiniERP.Domain.Common;
using MiniERP.Domain.Entities;
using Moq;

namespace MiniERP.Tests.Services;

public class WarehouseServiceTests
{
    private readonly Mock<IWarehouseRepository> _repo = new();
    private readonly Mock<IUnitOfWork> _uow = new();
    private readonly Mock<ITenantProvider> _tenant = new();

    private WarehouseService CreateService()
    {
        _tenant.Setup(t => t.GetTenantId()).Returns("tenant-1");
        _uow.Setup(u => u.SaveChangesAsync(default)).ReturnsAsync(1);
        return new(_repo.Object, _uow.Object, _tenant.Object);
    }

    [Fact]
    public async Task ResolveWarehouseIdAsync_Empty_UsesDefault()
    {
        var defId = Guid.NewGuid();
        _repo.Setup(r => r.GetDefaultAsync()).ReturnsAsync(new Warehouse
        {
            Id = defId,
            Code = "ANA",
            IsDefault = true,
            IsActive = true
        });

        var id = await CreateService().ResolveWarehouseIdAsync(null);
        Assert.Equal(defId, id);
    }

    [Fact]
    public async Task CreateAsync_DuplicateCode_ThrowsConflict()
    {
        _repo.Setup(r => r.GetByCodeAsync("ANA")).ReturnsAsync(new Warehouse { Code = "ANA" });

        await Assert.ThrowsAsync<ConflictException>(() =>
            CreateService().CreateAsync(new CreateWarehouseDto { Code = "ana", Name = "Ana" }));
    }

    [Fact]
    public async Task UpdateAsync_CannotDeactivateDefault()
    {
        var id = Guid.NewGuid();
        _repo.Setup(r => r.GetByIdAsync(id)).ReturnsAsync(new Warehouse
        {
            Id = id,
            Code = "ANA",
            Name = "Ana Depo",
            IsDefault = true,
            IsActive = true
        });
        _repo.Setup(r => r.GetByCodeAsync("ANA")).ReturnsAsync((Warehouse?)null);

        await Assert.ThrowsAsync<BusinessRuleException>(() =>
            CreateService().UpdateAsync(id, new UpdateWarehouseDto
            {
                Code = "ANA",
                Name = "Ana Depo",
                IsDefault = true,
                IsActive = false
            }));
    }

    [Fact]
    public async Task UpdateAsync_CannotClearDefaultFlag()
    {
        var id = Guid.NewGuid();
        _repo.Setup(r => r.GetByIdAsync(id)).ReturnsAsync(new Warehouse
        {
            Id = id,
            Code = "ANA",
            Name = "Ana Depo",
            IsDefault = true,
            IsActive = true
        });
        _repo.Setup(r => r.GetByCodeAsync("ANA")).ReturnsAsync((Warehouse?)null);
        _repo.Setup(r => r.CountActiveAsync()).ReturnsAsync(3);

        await Assert.ThrowsAsync<BusinessRuleException>(() =>
            CreateService().UpdateAsync(id, new UpdateWarehouseDto
            {
                Code = "ANA",
                Name = "Ana Depo",
                IsDefault = false,
                IsActive = true
            }));
    }
}
