namespace MiniERP.Application.DTOs.Invoice;

public class CancelInvoiceDto
{
    /// <summary>Denetim izi için zorunlu iptal gerekçesi.</summary>
    public string Reason { get; set; } = string.Empty;
}
