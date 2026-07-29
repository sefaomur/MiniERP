using MiniERP.Application.Common.Exceptions;
using MiniERP.Application.Common.Interfaces;
using MiniERP.Application.DTOs.Customer;
using MiniERP.Application.Services;
using MiniERP.Domain.Entities;
using MiniERP.Domain.Enums;
using Moq;

namespace MiniERP.Tests.Services;

public class CustomerServiceTests
{
    private readonly Mock<ICustomerRepository> _repo = new();
    private readonly Mock<IInvoiceRepository> _invoiceRepo = new();
    private readonly Mock<IPaymentRepository> _paymentRepo = new();

    private CustomerService CreateService()
    {
        _paymentRepo.Setup(r => r.GetByCustomerAsync(It.IsAny<Guid>()))
            .ReturnsAsync(Array.Empty<Payment>());
        return new(_repo.Object, _invoiceRepo.Object, _paymentRepo.Object);
    }

    private Guid SetupCustomer(CustomerType type)
    {
        var id = Guid.NewGuid();
        _repo.Setup(r => r.GetByIdAsync(id)).ReturnsAsync(new Customer
        {
            Id = id,
            Name = "Acme",
            Type = type
        });
        return id;
    }

    private static UpdateCustomerDto UpdateDto(CustomerType type) => new()
    {
        Name = "Acme",
        TaxNumber = "1",
        Phone = "",
        Email = "",
        Type = type
    };

    [Fact]
    public async Task UpdateAsync_TypeChangeWithDocuments_Throws()
    {
        var id = SetupCustomer(CustomerType.Customer);
        _invoiceRepo.Setup(r => r.AnyForCustomerAsync(id)).ReturnsAsync(true);

        await Assert.ThrowsAsync<BusinessRuleException>(() =>
            CreateService().UpdateAsync(id, UpdateDto(CustomerType.Supplier)));
    }

    [Fact]
    public async Task UpdateAsync_SameTypeWithDocuments_Succeeds()
    {
        var id = SetupCustomer(CustomerType.Customer);
        _invoiceRepo.Setup(r => r.AnyForCustomerAsync(id)).ReturnsAsync(true);

        await CreateService().UpdateAsync(id, UpdateDto(CustomerType.Customer));

        _repo.Verify(r => r.SaveChangesAsync(), Times.Once);
    }

    [Fact]
    public async Task DeleteAsync_WithDocuments_Throws()
    {
        var id = SetupCustomer(CustomerType.Supplier);
        _invoiceRepo.Setup(r => r.AnyForCustomerAsync(id)).ReturnsAsync(true);

        await Assert.ThrowsAsync<BusinessRuleException>(() => CreateService().DeleteAsync(id));
        _repo.Verify(r => r.Delete(It.IsAny<Customer>()), Times.Never);
    }

    [Fact]
    public async Task DeleteAsync_WithoutDocuments_Deletes()
    {
        var id = SetupCustomer(CustomerType.Supplier);
        _invoiceRepo.Setup(r => r.AnyForCustomerAsync(id)).ReturnsAsync(false);

        await CreateService().DeleteAsync(id);

        _repo.Verify(r => r.Delete(It.Is<Customer>(c => c.Id == id)), Times.Once);
    }
}
