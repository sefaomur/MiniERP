using MiniERP.Application.Common.Exceptions;
using MiniERP.Application.Common.Interfaces;
using MiniERP.Application.DTOs.Customer;
using MiniERP.Application.Services.Interfaces;
using MiniERP.Domain.Entities;

namespace MiniERP.Application.Services;

public class CustomerService : ICustomerService
{
    private readonly ICustomerRepository _repository;

    public CustomerService(ICustomerRepository repository)
    {
        _repository = repository;
    }

    public async Task<IEnumerable<CustomerDto>> GetAllAsync()
    {
        var customers = await _repository.GetAllAsync();
        return customers.Select(c => new CustomerDto
        {
            Id = c.Id,
            Name = c.Name,
            TaxNumber = c.TaxNumber,
            Phone = c.Phone,
            Email = c.Email,
            Type = c.Type
        });
    }

    public async Task<CustomerDto?> GetByIdAsync(Guid id)
    {
        var c = await _repository.GetByIdAsync(id);
        if (c == null) return null;

        return new CustomerDto
        {
            Id = c.Id, Name = c.Name, TaxNumber = c.TaxNumber, Phone = c.Phone, Email = c.Email, Type = c.Type
        };
    }

    public async Task<CustomerDto> CreateAsync(CreateCustomerDto dto)
    {
        var customer = new Customer
        {
            Name = dto.Name,
            TaxNumber = dto.TaxNumber,
            Phone = dto.Phone,
            Email = dto.Email,
            Type = dto.Type
        };

        await _repository.AddAsync(customer);
        await _repository.SaveChangesAsync();

        return await GetByIdAsync(customer.Id) ?? throw new NotFoundException("Kayıt hatası.");
    }

    public async Task UpdateAsync(Guid id, UpdateCustomerDto dto)
    {
        var customer = await _repository.GetByIdAsync(id);
        if (customer == null) throw new NotFoundException("Cari bulunamadı.");

        customer.Name = dto.Name;
        customer.TaxNumber = dto.TaxNumber;
        customer.Phone = dto.Phone;
        customer.Email = dto.Email;
        customer.Type = dto.Type;

        _repository.Update(customer);
        await _repository.SaveChangesAsync();
    }

    public async Task DeleteAsync(Guid id)
    {
        var customer = await _repository.GetByIdAsync(id);
        if (customer == null) throw new NotFoundException("Cari bulunamadı.");

        _repository.Delete(customer);
        await _repository.SaveChangesAsync();
    }
}