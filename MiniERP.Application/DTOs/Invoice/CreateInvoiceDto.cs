using MiniERP.Domain.Enums;
using MiniERP.Application.DTOs.TaxDefinition;

namespace MiniERP.Application.DTOs.Invoice;

public class CreateInvoiceDto
{
    public Guid CustomerId { get; set; }
    public InvoiceType Type { get; set; }
    public string? ExternalInvoiceNumber { get; set; }
    public string? Description { get; set; }
    public List<CreateInvoiceLineDto> Lines { get; set; } = new();
}

public class CreateInvoiceLineDto
{
    public Guid ProductId { get; set; }
    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; } // KDV hariç
    public List<SelectedTaxDto> Taxes { get; set; } = new();
}
