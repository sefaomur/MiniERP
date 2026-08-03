using MiniERP.Domain.Common;

namespace MiniERP.Domain.Entities;

/// <summary>Reçetedeki sıralı operasyon adımı ve süresi.</summary>
public class BomOperation : BaseEntity, IMustHaveTenant
{
    public string TenantId { get; set; } = string.Empty;

    public Guid BomId { get; set; }
    public Bom? Bom { get; set; }

    public Guid OperationId { get; set; }
    public Operation? Operation { get; set; }

    public Guid? WorkCenterId { get; set; }
    public WorkCenter? WorkCenter { get; set; }

    /// <summary>1-based sıra.</summary>
    public int Sequence { get; set; }

    /// <summary>Bu adımın süresi (dakika).</summary>
    public int DurationMinutes { get; set; }
}
