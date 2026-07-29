using MiniERP.Application.Common.Exceptions;
using MiniERP.Application.Common.Interfaces;
using MiniERP.Application.DTOs.Customer;
using MiniERP.Application.Services.Interfaces;
using MiniERP.Domain.Entities;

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

        // Tür değişimi geçmiş belgelerin borç/alacak yönünü ters çevirir; bakiye ve
        // ekstre hatalı çıkar. Hareketi olan cari sadece müşteri↔tedarikçi dışı
        // alanlarda güncellenebilir.
        if (customer.Type != dto.Type && await HasTransactionsAsync(id))
            throw new BusinessRuleException(
                "Hareket görmüş carinin türü değiştirilemez. Yeni bir cari kartı açın.");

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

        if (await HasTransactionsAsync(id))
            throw new BusinessRuleException(
                "Belge veya tahsilat kaydı olan cari silinemez.");

        _repository.Delete(customer);
        await _repository.SaveChangesAsync();
    }
}