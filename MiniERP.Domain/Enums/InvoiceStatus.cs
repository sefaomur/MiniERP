namespace MiniERP.Domain.Enums;

public enum InvoiceStatus
{
    Draft = 1,              // Taslak (geriye dönük)
    Issued = 2,             // Depo onayladı; stok uygulandı
    Paid = 3,               // Ödendi
    PendingWarehouse = 4,   // Depo onayı bekliyor (stok yok)
    Cancelled = 5,          // İptal edildi; stok ters kayıtla geri alındı
    Rejected = 6            // Depo reddetti; stok girmedi, sipariş yeniden sevke açıldı
}
