namespace MiniERP.Application.DTOs.Invoice;

public class ApproveWarehouseLineLotDto
{
    public Guid InvoiceLineId { get; set; }
    public string LotNumber { get; set; } = string.Empty;
    public DateTime? ExpiryDate { get; set; }
}

public class ApproveWarehouseDto
{
    public List<ApproveWarehouseLineLotDto> LineLots { get; set; } = new();
}
