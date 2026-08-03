using MiniERP.Application.DTOs.Customer;

namespace MiniERP.Application.Services.Interfaces;

public interface ICustomerAccountService
{
    Task<CustomerAccountDetailDto> GetDetailAsync(Guid customerId, DateTime? asOf = null);
}
