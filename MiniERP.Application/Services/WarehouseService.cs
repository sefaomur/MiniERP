using MiniERP.Application.Common.Exceptions;
using MiniERP.Application.Common.Interfaces;
using MiniERP.Application.DTOs.Warehouse;
using MiniERP.Application.Services.Interfaces;
using MiniERP.Domain.Common;
using MiniERP.Domain.Entities;
using MiniERP.Domain.Enums;

namespace MiniERP.Application.Services;

public class WarehouseService : IWarehouseService
{
    private readonly IWarehouseRepository _warehouseRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ITenantProvider _tenantProvider;

    public WarehouseService(
        IWarehouseRepository warehouseRepository,
        IUnitOfWork unitOfWork,
        ITenantProvider tenantProvider)
    {
        _warehouseRepository = warehouseRepository;
        _unitOfWork = unitOfWork;
        _tenantProvider = tenantProvider;
    }

    public async Task<IReadOnlyList<WarehouseDto>> GetAllAsync()
    {
        var list = await _warehouseRepository.GetAllAsync();
        return list.Select(Map).ToList();
    }

    public async Task<WarehouseDto?> GetByIdAsync(Guid id)
    {
        var wh = await _warehouseRepository.GetByIdAsync(id);
        return wh == null ? null : Map(wh);
    }

    public async Task<Guid> ResolveWarehouseIdAsync(Guid? warehouseId)
    {
        if (warehouseId.HasValue && warehouseId.Value != Guid.Empty)
        {
            var wh = await _warehouseRepository.GetByIdAsync(warehouseId.Value)
                ?? throw new NotFoundException("Depo bulunamadı.");
            if (!wh.IsActive)
                throw new BusinessRuleException("Seçilen depo pasif.");
            return wh.Id;
        }

        var def = await _warehouseRepository.GetDefaultAsync()
            ?? throw new BusinessRuleException("Varsayılan depo tanımlı değil. Önce depo oluşturun.");
        return def.Id;
    }

    public async Task EnsureDefaultWarehouseAsync(string tenantId)
    {
        var existing = await _warehouseRepository.GetDefaultAsync();
        if (existing != null)
            return;

        await _warehouseRepository.AddAsync(new Warehouse
        {
            TenantId = tenantId,
            Code = "ANA",
            Name = "Ana Depo",
            Kind = WarehouseKind.Storage,
            IsDefault = true,
            IsActive = true
        });
    }

    public async Task EnsureWipWarehouseAsync(string? tenantId = null)
    {
        var all = await _warehouseRepository.GetAllAsync();
        if (all.Any(w => w.Kind == WarehouseKind.Wip && w.IsActive))
            return;

        var tid = tenantId ?? _tenantProvider.GetTenantId();
        await _warehouseRepository.AddAsync(new Warehouse
        {
            TenantId = tid,
            Code = "WIP",
            Name = "Üretim WIP",
            Kind = WarehouseKind.Wip,
            IsDefault = false,
            IsActive = true
        });
        await _unitOfWork.SaveChangesAsync();
    }

    public async Task<WarehouseDto> CreateAsync(CreateWarehouseDto dto)
    {
        var code = dto.Code.Trim().ToUpperInvariant();
        if (await _warehouseRepository.GetByCodeAsync(code) != null)
            throw new ConflictException("Bu depo kodu zaten kullanılıyor.");

        if (dto.IsDefault)
            await ClearDefaultFlagsAsync();

        var hasAny = (await _warehouseRepository.GetAllAsync()).Count > 0;
        var warehouse = new Warehouse
        {
            Code = code,
            Name = dto.Name.Trim(),
            Kind = dto.Kind,
            IsDefault = dto.IsDefault || !hasAny,
            IsActive = true
        };

        await _warehouseRepository.AddAsync(warehouse);
        await _unitOfWork.SaveChangesAsync();
        return Map(warehouse);
    }

    public async Task<WarehouseDto> UpdateAsync(Guid id, UpdateWarehouseDto dto)
    {
        var warehouse = await _warehouseRepository.GetByIdAsync(id)
            ?? throw new NotFoundException("Depo bulunamadı.");

        var code = dto.Code.Trim().ToUpperInvariant();
        var other = await _warehouseRepository.GetByCodeAsync(code);
        if (other != null && other.Id != id)
            throw new ConflictException("Bu depo kodu zaten kullanılıyor.");

        if (!dto.IsActive && warehouse.IsDefault)
            throw new BusinessRuleException("Varsayılan depo pasifleştirilemez. Önce başka depoyu varsayılan yapın.");

        if (!dto.IsDefault && warehouse.IsDefault)
            throw new BusinessRuleException("Varsayılan depo işareti kaldırılamaz. Önce başka bir depoyu varsayılan yapın.");

        if (dto.IsDefault)
            await ClearDefaultFlagsAsync();

        warehouse.Code = code;
        warehouse.Name = dto.Name.Trim();
        warehouse.Kind = dto.Kind;
        warehouse.IsDefault = dto.IsDefault;
        warehouse.IsActive = dto.IsActive;
        warehouse.UpdatedAt = DateTime.UtcNow;

        _warehouseRepository.Update(warehouse);
        await _unitOfWork.SaveChangesAsync();
        return Map(warehouse);
    }

    private async Task ClearDefaultFlagsAsync()
    {
        var all = await _warehouseRepository.GetAllAsync();
        foreach (var w in all.Where(x => x.IsDefault))
        {
            w.IsDefault = false;
            _warehouseRepository.Update(w);
        }
    }

    private static WarehouseDto Map(Warehouse w) => new()
    {
        Id = w.Id,
        Code = w.Code,
        Name = w.Name,
        Kind = w.Kind,
        IsDefault = w.IsDefault,
        IsActive = w.IsActive
    };
}
