using MiniERP.Domain.Common;
using MiniERP.Domain.Enums;

namespace MiniERP.Domain.Entities;

public class Customer : BaseEntity, IMustHaveTenant
{
    public string TenantId { get; set; } = string.Empty;

    // Firma veya Kişi Adı
    public string Name { get; set; } = string.Empty;

    public string? TaxNumber { get; set; } // Vergi No
    public string? Phone { get; set; }
    public string? Email { get; set; }

    /// <summary>Açık adres (sokak, no, semt).</summary>
    public string? Address { get; set; }

    public string? City { get; set; }

    /// <summary>Varsayılan vade (gün); sipariş/faturaya kopyalanabilir.</summary>
    public int? DefaultPaymentTermDays { get; set; }

    /// <summary>Risk / kredi limiti; null = limitsiz.</summary>
    public decimal? CreditLimit { get; set; }

    // Müşteri mi Tedarikçi mi?
    public CustomerType Type { get; set; }
}
