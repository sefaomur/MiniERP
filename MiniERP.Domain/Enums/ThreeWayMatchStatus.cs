namespace MiniERP.Domain.Enums;

/// <summary>Alış faturasında PO × mal kabul × tedarikçi faturası eşleşme sonucu.</summary>
public enum ThreeWayMatchStatus
{
    /// <summary>Satış belgeleri veya eşleşme uygulanmayan kayıtlar.</summary>
    NotApplicable = 1,

    /// <summary>Miktar ve birim fiyat tolerans içinde uyuşuyor.</summary>
    Matched = 2,

    /// <summary>Fiyat sapması kullanıcı gerekçesiyle kabul edildi.</summary>
    PriceVarianceAccepted = 3,

    /// <summary>Miktar sapması kullanıcı gerekçesiyle kabul edildi (nadir; genelde engellenir).</summary>
    QuantityVarianceAccepted = 4
}
