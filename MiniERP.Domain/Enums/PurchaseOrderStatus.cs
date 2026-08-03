namespace MiniERP.Domain.Enums;

public enum PurchaseOrderStatus
{
    Draft = 1,
    Confirmed = 2,
    Cancelled = 3,
    PartiallyReceived = 4,
    Received = 5,

    /// <summary>Mal kabul irsaliyesi kesildi; stok girişi depo onayını bekliyor.</summary>
    AwaitingWarehouse = 6
}
