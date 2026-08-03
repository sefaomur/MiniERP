namespace MiniERP.Domain.Enums;

public enum DocumentKind
{
    Invoice = 1,     // Fatura
    Waybill = 2,     // İrsaliye
    CreditNote = 3,  // Alacak dekontu (iade / müşteri veya tedarikçi lehine fiyat farkı)
    DebitNote = 4    // Borç dekontu (ekstra borç / fiyat artışı; stoksuz)
}
