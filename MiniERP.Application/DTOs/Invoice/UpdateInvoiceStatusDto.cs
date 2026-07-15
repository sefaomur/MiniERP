using MiniERP.Domain.Enums;

namespace MiniERP.Application.DTOs.Invoice;

public class UpdateInvoiceStatusDto
{
    public InvoiceStatus Status { get; set; }
}
