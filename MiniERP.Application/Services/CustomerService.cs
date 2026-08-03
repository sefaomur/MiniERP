using MiniERP.Application.Common.Exceptions;
using MiniERP.Application.Common.Interfaces;
using MiniERP.Application.DTOs.Customer;
using MiniERP.Application.Services.Interfaces;
using MiniERP.Domain.Entities;
using MiniERP.Domain.Enums;

namespace MiniERP.Application.Services;

public class CustomerService : ICustomerService
{
    private readonly ICustomerRepository _repository;
    private readonly IInvoiceRepository _invoiceRepository;
    private readonly IPaymentRepository _paymentRepository;

    public CustomerService(
        ICustomerRepository repository,
        IInvoiceRepository invoiceRepository,
        IPaymentRepository paymentRepository)
    {
        _repository = repository;
        _invoiceRepository = invoiceRepository;
        _paymentRepository = paymentRepository;
    }

    private async Task<bool> HasTransactionsAsync(Guid customerId) =>
        await _invoiceRepository.AnyForCustomerAsync(customerId) ||
        (await _paymentRepository.GetByCustomerAsync(customerId)).Count > 0;

    private static CustomerDto Map(Customer c) => new()
    {
        Id = c.Id,
        Name = c.Name,
        TaxNumber = c.TaxNumber,
        Phone = c.Phone,
        Email = c.Email,
        Address = c.Address,
        City = c.City,
        DefaultPaymentTermDays = c.DefaultPaymentTermDays,
        CreditLimit = c.CreditLimit,
        Type = c.Type
    };

    public async Task<IEnumerable<CustomerDto>> GetAllAsync()
    {
        var customers = await _repository.GetAllAsync();
        return customers.Select(Map);
    }

    public async Task<CustomerDto?> GetByIdAsync(Guid id)
    {
        var c = await _repository.GetByIdAsync(id);
        return c == null ? null : Map(c);
    }

    public async Task<CustomerDto> CreateAsync(CreateCustomerDto dto)
    {
        EnsureCommercialFields(dto.DefaultPaymentTermDays, dto.CreditLimit);

        var customer = new Customer
        {
            Name = dto.Name.Trim(),
            TaxNumber = Normalize(dto.TaxNumber),
            Phone = Normalize(dto.Phone),
            Email = Normalize(dto.Email),
            Address = Normalize(dto.Address),
            City = Normalize(dto.City),
            DefaultPaymentTermDays = dto.DefaultPaymentTermDays,
            CreditLimit = dto.CreditLimit,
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

        EnsureCommercialFields(dto.DefaultPaymentTermDays, dto.CreditLimit);

        // Hareketli cari müşteri veya tedarikçiden "her ikisi" rolüne genişletilebilir.
        // Rolü ters çevirmek ya da daraltmak geçmiş belge yönleriyle çelişir.
        var isSafeRoleExpansion =
            customer.Type != CustomerType.Both &&
            dto.Type == CustomerType.Both;
        if (customer.Type != dto.Type &&
            !isSafeRoleExpansion &&
            await HasTransactionsAsync(id))
            throw new BusinessRuleException(
                "Hareket görmüş carinin rolü ters çevrilemez veya daraltılamaz.");

        customer.Name = dto.Name.Trim();
        customer.TaxNumber = Normalize(dto.TaxNumber);
        customer.Phone = Normalize(dto.Phone);
        customer.Email = Normalize(dto.Email);
        customer.Address = Normalize(dto.Address);
        customer.City = Normalize(dto.City);
        customer.DefaultPaymentTermDays = dto.DefaultPaymentTermDays;
        customer.CreditLimit = dto.CreditLimit;
        customer.Type = dto.Type;

        _repository.Update(customer);
        await _repository.SaveChangesAsync();
    }

    public async Task DeleteAsync(Guid id)
    {
        var customer = await _repository.GetByIdAsync(id);
        if (customer == null) throw new NotFoundException("Cari bulunamadı.");

        if (await HasTransactionsAsync(id))
            throw new BusinessRuleException(
                "Belge veya tahsilat kaydı olan cari silinemez.");

        _repository.Delete(customer);
        await _repository.SaveChangesAsync();
    }

    private static void EnsureCommercialFields(int? paymentTermDays, decimal? creditLimit)
    {
        if (paymentTermDays is < 0 or > 3650)
            throw new BusinessRuleException("Vade günü 0–3650 aralığında olmalıdır.");
        if (creditLimit is < 0)
            throw new BusinessRuleException("Risk limiti negatif olamaz.");
    }

    private static string? Normalize(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
