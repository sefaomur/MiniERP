using MiniERP.Domain.Enums;

namespace MiniERP.Application.DTOs.Bom;

public class BomLineDto
{
    public Guid Id { get; set; }
    public Guid ComponentProductId { get; set; }
    public string ComponentProductName { get; set; } = string.Empty;
    public string ComponentSku { get; set; } = string.Empty;
    public ProductType ComponentProductType { get; set; }
    public decimal Quantity { get; set; }
    public Guid? BackflushOperationId { get; set; }
    public string? BackflushOperationName { get; set; }
}

public class BomOperationDto
{
    public Guid Id { get; set; }
    public Guid OperationId { get; set; }
    public string OperationName { get; set; } = string.Empty;
    public Guid? WorkCenterId { get; set; }
    public string? WorkCenterCode { get; set; }
    public string? WorkCenterName { get; set; }
    public int Sequence { get; set; }
    public int DurationMinutes { get; set; }
}

public class BomDto
{
    public Guid Id { get; set; }
    public Guid ProductId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public ProductType ProductType { get; set; }
    public List<BomLineDto> Lines { get; set; } = new();
    public List<BomOperationDto> Operations { get; set; } = new();
    public int TotalDurationMinutes { get; set; }
}

public class UpsertBomLineDto
{
    public Guid ComponentProductId { get; set; }
    public decimal Quantity { get; set; }
    public Guid? BackflushOperationId { get; set; }
}

public class UpsertBomOperationDto
{
    public Guid OperationId { get; set; }
    public int Sequence { get; set; }
    public int DurationMinutes { get; set; }
    public Guid? WorkCenterId { get; set; }
}

public class UpsertBomDto
{
    public List<UpsertBomLineDto> Lines { get; set; } = new();
    public List<UpsertBomOperationDto> Operations { get; set; } = new();
}
