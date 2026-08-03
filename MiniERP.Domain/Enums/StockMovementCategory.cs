namespace MiniERP.Domain.Enums;

public enum StockMovementCategory
{
    Purchase = 1,   // Satın Alma (Tedarikçiden mal girişi)
    Sales = 2,      // Satış (Müşteriye mal çıkışı)
    Adjustment = 3, // Depo Sayım / Manuel Düzeltme (fire, sayım farkı vb.)
    Production = 4, // Üretim (bileşen çıkış / mamül giriş)
    Transfer = 5,   // Depolar arası transfer

    /// <summary>Satış iadesi / satış belgesi iptali (ciroyu netler).</summary>
    SalesReturn = 6,

    /// <summary>Alış iadesi / alış belgesi iptali (alımı netler).</summary>
    PurchaseReturn = 7
}
