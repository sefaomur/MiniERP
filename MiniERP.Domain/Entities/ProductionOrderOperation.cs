using MiniERP.Domain.Common;
using MiniERP.Domain.Enums;

namespace MiniERP.Domain.Entities;

/// <summary>Üretim emri operasyon adımı (BOM snapshot).</summary>
public class ProductionOrderOperation : BaseEntity, IMustHaveTenant
{
    public string TenantId { get; set; } = string.Empty;

    public Guid ProductionOrderId { get; set; }
    public ProductionOrder? ProductionOrder { get; set; }

    public Guid OperationId { get; set; }
    public string OperationName { get; set; } = string.Empty;

    /// <summary>1-based sıra.</summary>
    public int Sequence { get; set; }

    public int DurationMinutes { get; set; }

    /// <summary>Bu adımda bildirilen tamamlanan mamül adedi (kümülatif).</summary>
    public int CompletedQuantity { get; set; }

    public ProductionOrderOperationStatus Status { get; set; } = ProductionOrderOperationStatus.Pending;
    public DateTime? CompletedAt { get; set; }

    /// <summary>Optimistic concurrency token — eşzamanlı adım bildirimi ilerlemeyi kaybetmez.</summary>
    public byte[] RowVersion { get; set; } = Array.Empty<byte>();
}
