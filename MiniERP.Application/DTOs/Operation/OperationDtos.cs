namespace MiniERP.Application.DTOs.Operation;

public class OperationDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public bool IsActive { get; set; }
}

public class CreateOperationDto
{
    public string Name { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
}

public class UpdateOperationDto
{
    public string Name { get; set; } = string.Empty;
    public bool IsActive { get; set; }
}
