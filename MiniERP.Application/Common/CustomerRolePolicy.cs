using MiniERP.Domain.Enums;

namespace MiniERP.Application.Common;

public static class CustomerRolePolicy
{
    public static bool CanBuy(CustomerType type) =>
        type is CustomerType.Customer or CustomerType.Both;

    public static bool CanSupply(CustomerType type) =>
        type is CustomerType.Supplier or CustomerType.Both;
}
