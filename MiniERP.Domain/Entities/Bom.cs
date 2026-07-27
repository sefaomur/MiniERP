using MiniERP.Domain.Common;

namespace MiniERP.Domain.Entities;

/// <summary>Reçete (BOM) — yarı mamül veya mamül için bileşen listesi.</summary>
public class Bom : BaseEntity, IMustHaveTenant
{
    public string TenantId { get; set; } = string.Empty;

    public Guid ProductId { get; set; }
    public Product? Product { get; set; }

    public ICollection<BomLine> Lines { get; set; } = new List<BomLine>();
    public ICollection<BomOperation> Operations { get; set; } = new List<BomOperation>();
}
