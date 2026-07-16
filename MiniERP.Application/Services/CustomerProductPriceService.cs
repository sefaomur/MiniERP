using MiniERP.Application.Common.Exceptions;
using MiniERP.Application.Common.Interfaces;
using MiniERP.Application.DTOs.CustomerProductPrice;
using MiniERP.Application.Services.Interfaces;
using MiniERP.Domain.Entities;

namespace MiniERP.Application.Services;

public class CustomerProductPriceService : ICustomerProductPriceService
{
    private readonly ICustomerProductPriceRepository _repository;

    public CustomerProductPriceService(ICustomerProductPriceRepository repository)
    {
        _repository = repository;
    }

    public async Task<IEnumerable<CustomerProductPriceDto>> GetAllAsync()
    {
        var prices = await _repository.GetAllAsync();
        return prices.Select(p => new CustomerProductPriceDto
        {
            Id = p.Id,
            CustomerId = p.CustomerId,
            CustomerName = p.Customer?.Name ?? "Bilinmiyor",
            ProductId = p.ProductId,
            ProductName = p.Product?.Name ?? "Bilinmiyor",
            SpecialPrice = p.SpecialPrice
        });
    }

    public async Task<CustomerProductPriceDto?> GetByIdAsync(Guid id)
    {
        var p = await _repository.GetByIdAsync(id);
        if (p == null) return null;

        return new CustomerProductPriceDto
        {
            Id = p.Id,
            CustomerId = p.CustomerId,
            CustomerName = p.Customer?.Name ?? "Bilinmiyor",
            ProductId = p.ProductId,
            ProductName = p.Product?.Name ?? "Bilinmiyor",
            SpecialPrice = p.SpecialPrice
        };
    }

    public async Task<CustomerProductPriceDto> CreateAsync(CreateCustomerProductPriceDto dto)
    {
        // Güvenlik Kuralı: Aynı müşteriye aynı ürün için 2. kez fiyat tanımlanmasın!
        var existingPrices = await _repository.GetAllAsync();
        if (existingPrices.Any(x => x.CustomerId == dto.CustomerId && x.ProductId == dto.ProductId))
        {
            throw new ConflictException("Bu müşteriye bu ürün için zaten özel bir fiyat tanımlanmış!");
        }

        var priceEntity = new CustomerProductPrice
        {
            CustomerId = dto.CustomerId,
            ProductId = dto.ProductId,
            SpecialPrice = dto.SpecialPrice
        };

        await _repository.AddAsync(priceEntity);
        await _repository.SaveChangesAsync();

        return await GetByIdAsync(priceEntity.Id) ?? throw new NotFoundException("Özel fiyat oluşturulamadı.");
    }

    public async Task UpdateAsync(Guid id, UpdateCustomerProductPriceDto dto)
    {
        var priceEntity = await _repository.GetByIdAsync(id);
        if (priceEntity == null) throw new NotFoundException("Özel fiyat kaydı bulunamadı.");

        priceEntity.SpecialPrice = dto.SpecialPrice;

        _repository.Update(priceEntity);
        await _repository.SaveChangesAsync();
    }

    public async Task DeleteAsync(Guid id)
    {
        var priceEntity = await _repository.GetByIdAsync(id);
        if (priceEntity == null) throw new NotFoundException("Özel fiyat kaydı bulunamadı.");

        _repository.Delete(priceEntity);
        await _repository.SaveChangesAsync();
    }
}