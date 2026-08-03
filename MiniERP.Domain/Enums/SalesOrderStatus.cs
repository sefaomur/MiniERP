namespace MiniERP.Domain.Enums;

public enum SalesOrderStatus
{
    Draft = 1,
    Confirmed = 2,
    Cancelled = 3,

    /// <summary>Tüm miktar depo onayı ile fiilen çıktı.</summary>
    Fulfilled = 4,

    /// <summary>En az bir sevk irsaliyesi depo onayı bekliyor.</summary>
    Shipping = 5,

    /// <summary>Bir kısmı sevk edildi; kalan miktar için yeni irsaliye açılabilir.</summary>
    PartiallyFulfilled = 6
}
