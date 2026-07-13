namespace MiniERP.Domain.Enums;

public enum StockMovementType
{
    Entry = 1, // Mal Girişi (Alım/İade vb. - Stoğu Artırır)
    Issue = 2  // Mal Çıkışı (Satış/Fire vb. - Stoğu Azaltır)
}