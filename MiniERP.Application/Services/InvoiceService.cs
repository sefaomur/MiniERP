using MiniERP.Application.Common;
using MiniERP.Application.Common.Exceptions;
using MiniERP.Application.Common.Interfaces;
using MiniERP.Application.DTOs.Invoice;
using MiniERP.Application.DTOs.TaxDefinition;
using MiniERP.Application.Services.Interfaces;
using MiniERP.Domain.Entities;
using MiniERP.Domain.Enums;

namespace MiniERP.Application.Services;

public class InvoiceService : IInvoiceService
{
    private readonly IInvoiceRepository _invoiceRepository;
    private readonly IProductRepository _productRepository;
    private readonly ICustomerRepository _customerRepository;
    private readonly ITaxDefinitionRepository _taxDefinitionRepository;

    public InvoiceService(
        IInvoiceRepository invoiceRepository,
        IProductRepository productRepository,
        ICustomerRepository customerRepository,
        ITaxDefinitionRepository taxDefinitionRepository)
    {
        _invoiceRepository = invoiceRepository;
        _productRepository = productRepository;
        _customerRepository = customerRepository;
        _taxDefinitionRepository = taxDefinitionRepository;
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

        if (dto.Type == InvoiceType.Purchase)
        {
            var externalNumber = dto.ExternalInvoiceNumber!.Trim();
            if (await _invoiceRepository.ExternalNumberExistsAsync(dto.CustomerId, externalNumber))
                throw new ConflictException("Bu tedarikçi fatura numarası daha önce kaydedilmiş.");
        }

        var invoice = new Invoice
        {
            CustomerId = dto.CustomerId,
            Type = dto.Type,
            Status = InvoiceStatus.Issued,
            IssueDate = DateTime.UtcNow,
            Description = dto.Description,
            ExternalInvoiceNumber = dto.Type == InvoiceType.Purchase
                ? dto.ExternalInvoiceNumber?.Trim()
                : null,
            InvoiceNumber = await GenerateInvoiceNumberAsync(dto.Type)
        };

        foreach (var lineDto in dto.Lines)
        {
            var product = await _productRepository.GetByIdAsync(lineDto.ProductId);
            if (product == null)
                throw new NotFoundException($"Ürün bulunamadı: {lineDto.ProductId}");

            var net = lineDto.Quantity * lineDto.UnitPrice;
            var applicability = dto.Type == InvoiceType.Purchase
                ? TaxApplicability.Purchase
                : TaxApplicability.Sales;
            var taxes = lineDto.Taxes.Count == 0
                ? new List<CalculatedTax>()
                : TaxCalculationHelper.Calculate(
                    net,
                    lineDto.Taxes,
                    await _taxDefinitionRepository.GetByIdsAsync(
                        lineDto.Taxes.Select(t => t.TaxDefinitionId).Distinct()),
                    applicability);
            var tax = taxes.Sum(t => t.TaxAmount);

            invoice.Lines.Add(new InvoiceLine
            {
                ProductId = product.Id,
                ProductName = product.Name,
                Quantity = lineDto.Quantity,
                UnitPrice = lineDto.UnitPrice,
                TaxAmount = tax,
                LineTotal = net + tax,
                Taxes = taxes.Select(t => new InvoiceLineTax
                {
                    TaxDefinitionId = t.Definition.Id,
                    TaxName = t.Definition.Name,
                    TaxCode = t.Definition.Code,
                    CalculationType = t.Definition.CalculationType,
                    AppliedValue = t.AppliedValue,
                    TaxAmount = t.TaxAmount
                }).ToList()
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

    private async Task<string> GenerateInvoiceNumberAsync(InvoiceType type)
    {
        var count = await _invoiceRepository.CountAsync();
        var prefix = type == InvoiceType.Sales ? "SAT" : "ALS";
        return $"{prefix}-{DateTime.UtcNow:yyyy}-{count + 1:D4}";
    }

    private static InvoiceDto MapToDto(Invoice i) => new()
    {
        Id = i.Id,
        InvoiceNumber = i.InvoiceNumber,
        ExternalInvoiceNumber = i.ExternalInvoiceNumber,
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
            StockMovementId = l.StockMovementId,
            ProductId = l.ProductId,
            ProductName = l.ProductName,
            Quantity = l.Quantity,
            UnitPrice = l.UnitPrice,
            Taxes = l.Taxes.Select(t => new AppliedTaxDto
            {
                TaxDefinitionId = t.TaxDefinitionId,
                TaxName = t.TaxName,
                TaxCode = t.TaxCode,
                CalculationType = t.CalculationType,
                AppliedValue = t.AppliedValue,
                TaxAmount = t.TaxAmount
            }).ToList(),
            TaxAmount = l.TaxAmount,
            LineTotal = l.LineTotal
        }).ToList()
    };
}
