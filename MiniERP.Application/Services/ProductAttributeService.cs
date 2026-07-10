using MiniERP.Application.Common.Interfaces;
using MiniERP.Application.DTOs.ProductAttribute;
using MiniERP.Application.Services.Interfaces;
using MiniERP.Domain.Entities;

namespace MiniERP.Application.Services;

public class ProductAttributeService : IProductAttributeService
{
    private readonly IProductAttributeRepository _repository;

    public ProductAttributeService(IProductAttributeRepository repository)
    {
        _repository = repository;
    }

    public async Task<IEnumerable<ProductAttributeDto>> GetAllAsync()
    {
        var attributes = await _repository.GetAllAsync();
        return attributes.Select(a => new ProductAttributeDto 
        { 
            Id = a.Id, Name = a.Name, Version = a.Version, IsActive = a.IsActive 
        });
    }

    public async Task<ProductAttributeDto?> GetByIdAsync(Guid id)
    {
        var a = await _repository.GetByIdAsync(id);
        if (a == null) return null;
        return new ProductAttributeDto { Id = a.Id, Name = a.Name, Version = a.Version, IsActive = a.IsActive };
    }

    public async Task<ProductAttributeDto> CreateAsync(CreateProductAttributeDto dto)
    {
        var attribute = new ProductAttribute { Name = dto.Name, Version = dto.Version, IsActive = dto.IsActive };
        await _repository.AddAsync(attribute);
        await _repository.SaveChangesAsync();
        return await GetByIdAsync(attribute.Id) ?? throw new Exception("Özellik oluşturulamadı.");
    }

    public async Task UpdateAsync(Guid id, UpdateProductAttributeDto dto)
    {
        var attribute = await _repository.GetByIdAsync(id);
        if (attribute == null) throw new Exception("Özellik bulunamadı.");
        
        attribute.Name = dto.Name;
        attribute.Version = dto.Version;
        attribute.IsActive = dto.IsActive;
        
        _repository.Update(attribute);
        await _repository.SaveChangesAsync();
    }

    public async Task DeleteAsync(Guid id)
    {
        var attribute = await _repository.GetByIdAsync(id);
        if (attribute == null) throw new Exception("Özellik bulunamadı.");
        
        _repository.Delete(attribute);
        await _repository.SaveChangesAsync();
    }
}