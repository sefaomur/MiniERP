namespace MiniERP.Application.DTOs.Invoice;

public class ApproveWarehouseLineLotDto
{
    public Guid InvoiceLineId { get; set; }
    public string LotNumber { get; set; } = string.Empty;
    public DateTime? ExpiryDate { get; set; }

    /// <summary>
    /// Depoda fiilen kabul edilen miktar. Boşsa belgedeki miktar kabul edilmiş sayılır.
    /// Belgeden farklıysa kalem miktarı ve tutarları fiili kabule göre düzeltilir.
    /// </summary>
    public int? AcceptedQuantity { get; set; }
}

public class ApproveWarehouseDto
{
    public List<ApproveWarehouseLineLotDto> LineLots { get; set; } = new();
    /// <summary>Boşsa varsayılan depo kullanılır.</summary>
    public Guid? WarehouseId { get; set; }
    /// <summary>Eksik/fazla kabul yapıldıysa zorunlu açıklama.</summary>
    public string? DiscrepancyNote { get; set; }
}

public class RejectWarehouseDto
{
    /// <summary>Denetim izi için zorunlu ret gerekçesi.</summary>
    public string Reason { get; set; } = string.Empty;
}
