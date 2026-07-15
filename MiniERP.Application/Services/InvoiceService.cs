using MiniERP.Application.Common.Exceptions;
using MiniERP.Application.Common.Interfaces;
using MiniERP.Application.DTOs.Invoice;
using MiniERP.Application.Services.Interfaces;
using MiniERP.Domain.Entities;
using MiniERP.Domain.Enums;

namespace MiniERP.Application.Services;

public class InvoiceService : IInvoiceService
{
    private readonly IInvoiceRepository _invoiceRepository;
    private readonly IProductRepository _productRepository;
    private readonly ICustomerRepository _customerRepository;

    public InvoiceService(
        IInvoiceRepository invoiceRepository,
        IProductRepository productRepository,
        ICustomerRepository customerRepository)
    {
        _invoiceRepository = invoiceRepository;
        _productRepository = productRepository;
        _customerRepository = customerRepository;
    }

    public async Task<IEnumerable<InvoiceDto>> GetAllAsync()
    {
        var invoices = await _invoiceRepository.GetAllAsync();
        return invoices.Select(MapToDto);
    }

    public async Task<InvoiceDto?> GetByIdAsync(Guid id)
    {
        var invoice = await _invoiceRepository.GetByIdAsync(id);
        return invoice == null ? null : MapToDto(invoice);
    }

    public async Task<InvoiceDto> CreateAsync(CreateInvoiceDto dto)
    {
        if (dto.Lines == null || dto.Lines.Count == 0)
            throw new BusinessRuleException("Fatura en az bir kalem içermelidir.");

        var customer = await _customerRepository.GetByIdAsync(dto.CustomerId);
        if (customer == null)
            throw new NotFoundException("Cari bulunamadı.");

        var invoice = new Invoice
        {
            CustomerId = dto.CustomerId,
            Type = dto.Type,
            Status = InvoiceStatus.Issued,
            IssueDate = DateTime.UtcNow,
            Description = dto.Description,
            InvoiceNumber = await GenerateInvoiceNumberAsync()
        };

        foreach (var lineDto in dto.Lines)
        {
            var product = await _productRepository.GetByIdAsync(lineDto.ProductId);
            if (product == null)
                throw new NotFoundException($"Ürün bulunamadı: {lineDto.ProductId}");

            var net = lineDto.Quantity * lineDto.UnitPrice;
            var tax = net * lineDto.TaxRate / 100m;

            invoice.Lines.Add(new InvoiceLine
            {
                ProductId = product.Id,
                ProductName = product.Name,
                Quantity = lineDto.Quantity,
                UnitPrice = lineDto.UnitPrice,
                TaxRate = lineDto.TaxRate,
                TaxAmount = tax,
                LineTotal = net + tax
            });
        }

        invoice.SubTotal = invoice.Lines.Sum(l => l.Quantity * l.UnitPrice);
        invoice.TaxTotal = invoice.Lines.Sum(l => l.TaxAmount);
        invoice.GrandTotal = invoice.Lines.Sum(l => l.LineTotal);

        await _invoiceRepository.AddAsync(invoice);
        await _invoiceRepository.SaveChangesAsync();

        // Müşteri adının dolu gelmesi için yeniden yükle.
        var created = await _invoiceRepository.GetByIdAsync(invoice.Id);
        return MapToDto(created ?? invoice);
    }

    public async Task UpdateStatusAsync(Guid id, UpdateInvoiceStatusDto dto)
    {
        var invoice = await _invoiceRepository.GetByIdAsync(id);
        if (invoice == null)
            throw new NotFoundException("Fatura bulunamadı.");

        invoice.Status = dto.Status;
        await _invoiceRepository.SaveChangesAsync();
    }

    public async Task DeleteAsync(Guid id)
    {
        var invoice = await _invoiceRepository.GetByIdAsync(id);
        if (invoice == null)
            throw new NotFoundException("Fatura bulunamadı.");

        _invoiceRepository.Delete(invoice);
        await _invoiceRepository.SaveChangesAsync();
    }

    private async Task<string> GenerateInvoiceNumberAsync()
    {
        var count = await _invoiceRepository.CountAsync();
        return $"INV-{DateTime.UtcNow:yyyy}-{count + 1:D4}";
    }

    private static InvoiceDto MapToDto(Invoice i) => new()
    {
        Id = i.Id,
        InvoiceNumber = i.InvoiceNumber,
        CustomerId = i.CustomerId,
        CustomerName = i.Customer?.Name ?? "Bilinmiyor",
        Type = i.Type,
        Status = i.Status,
        IssueDate = i.IssueDate,
        SubTotal = i.SubTotal,
        TaxTotal = i.TaxTotal,
        GrandTotal = i.GrandTotal,
        Description = i.Description,
        CreatedAt = i.CreatedAt,
        Lines = i.Lines.Select(l => new InvoiceLineDto
        {
            Id = l.Id,
            ProductId = l.ProductId,
            ProductName = l.ProductName,
            Quantity = l.Quantity,
            UnitPrice = l.UnitPrice,
            TaxRate = l.TaxRate,
            TaxAmount = l.TaxAmount,
            LineTotal = l.LineTotal
        }).ToList()
    };
}
