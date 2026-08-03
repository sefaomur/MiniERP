using MiniERP.Domain.Common;

namespace MiniERP.Domain.Entities;

/// <summary>İş merkezi — kapasite ve shop-floor kuyruğu için.</summary>
public class WorkCenter : BaseEntity, IMustHaveTenant
{
    public string TenantId { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;

    /// <summary>Saatlik kapasite (adet); null ise kapasite hesabı yapılmaz.</summary>
    public decimal? CapacityPerHour { get; set; }
}
