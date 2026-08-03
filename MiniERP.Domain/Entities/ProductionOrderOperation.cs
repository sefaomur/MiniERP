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

    public Guid? WorkCenterId { get; set; }
    public string? WorkCenterCode { get; set; }
    public string? WorkCenterName { get; set; }

    /// <summary>1-based sıra.</summary>
    public int Sequence { get; set; }

    public int DurationMinutes { get; set; }

    /// <summary>Bu adımda bildirilen tamamlanan iyi mamül adedi (kümülatif).</summary>
    public int CompletedQuantity { get; set; }

    /// <summary>Bu adımda bildirilen fire (kümülatif).</summary>
    public int ScrappedQuantity { get; set; }

    /// <summary>Bu adımda önceki operasyona geri gönderilen yeniden iş (kümülatif).</summary>
    public int ReworkedQuantity { get; set; }

    public ProductionOrderOperationStatus Status { get; set; } = ProductionOrderOperationStatus.Pending;
    public DateTime? StartedAt { get; set; }
    public DateTime? CompletedAt { get; set; }

    /// <summary>Optimistic concurrency token — eşzamanlı adım bildirimi ilerlemeyi kaybetmez.</summary>
    public byte[] RowVersion { get; set; } = Array.Empty<byte>();
}
