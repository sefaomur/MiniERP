namespace MiniERP.Application.DTOs.WorkCenter;

public class WorkCenterDto
{
    public Guid Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public bool IsActive { get; set; }
    public decimal? CapacityPerHour { get; set; }
}

public class CreateWorkCenterDto
{
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public decimal? CapacityPerHour { get; set; }
}

public class UpdateWorkCenterDto
{
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
    public decimal? CapacityPerHour { get; set; }
}
