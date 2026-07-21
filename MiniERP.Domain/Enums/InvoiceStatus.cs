namespace MiniERP.Domain.Enums;

public enum InvoiceStatus
{
    Draft = 1,              // Taslak (geriye dönük)
    Issued = 2,             // Depo onayladı; stok uygulandı
    Paid = 3,               // Ödendi
    PendingWarehouse = 4    // Depo onayı bekliyor (stok yok)
}
