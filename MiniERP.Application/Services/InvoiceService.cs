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
    private readonly IStockMovementRepository _movementRepository;
    private readonly IUnitOfWork _unitOfWork;

    public InvoiceService(
        IInvoiceRepository invoiceRepository,
        IProductRepository productRepository,
        IStockMovementRepository movementRepository,
        IUnitOfWork unitOfWork)
    {
        _invoiceRepository = invoiceRepository;
        _productRepository = productRepository;
        _movementRepository = movementRepository;
        _unitOfWork = unitOfWork;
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

    public async Task UpdateStatusAsync(Guid id, UpdateInvoiceStatusDto dto)
    {
        var invoice = await _invoiceRepository.GetByIdAsync(id);
        if (invoice == null)
            throw new NotFoundException("Fatura bulunamadı.");

        if (invoice.Status == InvoiceStatus.PendingWarehouse)
            throw new BusinessRuleException("Depo onayı bekleyen belge mali olarak işaretlenemez. Önce depocu onaylamalı.");

        if (invoice.DocumentKind == DocumentKind.Waybill && dto.Status == InvoiceStatus.Paid)
            throw new BusinessRuleException("İrsaliye ödendi olarak işaretlenemez.");

        invoice.Status = dto.Status;
        await _invoiceRepository.SaveChangesAsync();
    }

    public async Task<InvoiceDto> ApproveWarehouseAsync(Guid id)
    {
        var invoice = await _invoiceRepository.GetByIdAsync(id);
        if (invoice == null)
            throw new NotFoundException("Belge bulunamadı.");

        if (invoice.Status != InvoiceStatus.PendingWarehouse)
            throw new BusinessRuleException("Yalnızca depo onayı bekleyen belgeler onaylanabilir.");

        if (invoice.Lines.Count == 0)
            throw new BusinessRuleException("Belgede onaylanacak kalem yok.");

        var category = invoice.Type == InvoiceType.Purchase
            ? StockMovementCategory.Purchase
            : StockMovementCategory.Sales;
        var movementType = invoice.Type == InvoiceType.Purchase
            ? StockMovementType.Entry
            : StockMovementType.Issue;

        await _unitOfWork.BeginTransactionAsync();
        try
        {
            foreach (var line in invoice.Lines)
            {
                var product = await _productRepository.GetByIdAsync(line.ProductId);
                if (product == null)
                    throw new NotFoundException($"Ürün bulunamadı: {line.ProductId}");

                if (movementType == StockMovementType.Issue && product.CurrentStock < line.Quantity)
                    throw new BusinessRuleException(
                        $"Yetersiz stok! Ürün: {product.Name} (Mevcut: {product.CurrentStock}, İstenen: {line.Quantity})");

                var movement = new StockMovement
                {
                    ProductId = product.Id,
                    CustomerId = invoice.CustomerId,
                    Type = movementType,
                    Category = category,
                    Quantity = line.Quantity,
                    UnitPrice = line.UnitPrice,
                    TaxAmount = line.TaxAmount,
                    LineTotal = line.LineTotal,
                    Description = invoice.Description,
                    Taxes = line.Taxes.Select(t => new StockMovementTax
                    {
                        TaxDefinitionId = t.TaxDefinitionId,
                        TaxName = t.TaxName,
                        TaxCode = t.TaxCode,
                        CalculationType = t.CalculationType,
                        AppliedValue = t.AppliedValue,
                        TaxAmount = t.TaxAmount
                    }).ToList()
                };

                await _movementRepository.AddAsync(movement);

                if (movementType == StockMovementType.Entry)
                    product.CurrentStock += line.Quantity;
                else
                    product.CurrentStock -= line.Quantity;

                _productRepository.Update(product);
                line.StockMovementId = movement.Id;
            }

            invoice.Status = InvoiceStatus.Issued;
            await _unitOfWork.SaveChangesAsync();
            await _unitOfWork.CommitTransactionAsync();
        }
        catch
        {
            await _unitOfWork.RollbackTransactionAsync();
            throw;
        }

        var refreshed = await _invoiceRepository.GetByIdAsync(invoice.Id);
        return MapToDto(refreshed ?? invoice);
    }

    public async Task DeleteAsync(Guid id)
    {
        var invoice = await _invoiceRepository.GetByIdAsync(id);
        if (invoice == null)
            throw new NotFoundException("Fatura bulunamadı.");

        if (invoice.Status == InvoiceStatus.Paid)
            throw new BusinessRuleException("Ödenmiş fatura silinemez.");

        var movementIds = invoice.Lines
            .Where(l => l.StockMovementId.HasValue)
            .Select(l => l.StockMovementId!.Value)
            .Distinct()
            .ToList();

        await _unitOfWork.BeginTransactionAsync();
        try
        {
            foreach (var movementId in movementIds)
            {
                var movement = await _movementRepository.GetByIdAsync(movementId);
                if (movement == null)
                    continue;

                var product = await _productRepository.GetByIdAsync(movement.ProductId);
                if (product == null)
                    throw new NotFoundException($"Ürün bulunamadı: {movement.ProductId}");

                if (movement.Type == StockMovementType.Entry)
                {
                    if (product.CurrentStock < movement.Quantity)
                        throw new BusinessRuleException(
                            $"Stok geri alınamıyor. Ürün: {product.Name} (Mevcut: {product.CurrentStock}, Geri alınacak: {movement.Quantity})");
                    product.CurrentStock -= movement.Quantity;
                }
                else
                {
                    product.CurrentStock += movement.Quantity;
                }

                _productRepository.Update(product);
                _movementRepository.Delete(movement);
            }

            _invoiceRepository.Delete(invoice);
            await _unitOfWork.SaveChangesAsync();
            await _unitOfWork.CommitTransactionAsync();
        }
        catch
        {
            await _unitOfWork.RollbackTransactionAsync();
            throw;
        }
    }

    private static InvoiceDto MapToDto(Invoice i) => new()
    {
        Id = i.Id,
        InvoiceNumber = i.InvoiceNumber,
        ExternalInvoiceNumber = i.ExternalInvoiceNumber,
        CustomerId = i.CustomerId,
        CustomerName = i.Customer?.Name ?? "Bilinmiyor",
        Type = i.Type,
        DocumentKind = i.DocumentKind,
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
