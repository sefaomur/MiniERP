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
    private readonly IStockMovementRepository _movementRepository;
    private readonly ILotStockService _lotStockService;
    private readonly IUnitOfWork _unitOfWork;

    public InvoiceService(
        IInvoiceRepository invoiceRepository,
        IProductRepository productRepository,
        IStockMovementRepository movementRepository,
        ILotStockService lotStockService,
        IUnitOfWork unitOfWork)
    {
        _invoiceRepository = invoiceRepository;
        _productRepository = productRepository;
        _movementRepository = movementRepository;
        _lotStockService = lotStockService;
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

    public async Task<InvoiceDto> ApproveWarehouseAsync(Guid id, ApproveWarehouseDto? dto = null)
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

        var lotByLine = (dto?.LineLots ?? new List<ApproveWarehouseLineLotDto>())
            .GroupBy(l => l.InvoiceLineId)
            .ToDictionary(g => g.Key, g => g.First());

        await _unitOfWork.BeginTransactionAsync();
        try
        {
            foreach (var line in invoice.Lines)
            {
                var product = await _productRepository.GetByIdAsync(line.ProductId);
                if (product == null)
                    throw new NotFoundException($"Ürün bulunamadı: {line.ProductId}");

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

                if (movementType == StockMovementType.Entry)
                {
                    string? lotNumber = null;
                    DateTime? expiry = null;
                    if (product.TrackLots)
                    {
                        if (!lotByLine.TryGetValue(line.Id, out var lotInfo) ||
                            string.IsNullOrWhiteSpace(lotInfo.LotNumber))
                        {
                            throw new BusinessRuleException(
                                $"Lot takibi açık ürün için lot numarası girin: {product.Name}");
                        }
                        lotNumber = lotInfo.LotNumber;
                        expiry = lotInfo.ExpiryDate;
                    }
                    await _lotStockService.ApplyEntryAsync(product, movement, lotNumber, expiry);
                }
                else
                {
                    await _lotStockService.ApplyIssueAsync(product, movement);
                }

                await _movementRepository.AddAsync(movement);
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

    public async Task<InvoiceDto> CreateInvoiceFromWaybillAsync(Guid waybillId)
    {
        var waybill = await _invoiceRepository.GetByIdAsync(waybillId);
        if (waybill == null)
            throw new NotFoundException("İrsaliye bulunamadı.");

        if (waybill.DocumentKind != DocumentKind.Waybill)
            throw new BusinessRuleException("Yalnızca irsaliyeden fatura oluşturulabilir.");

        if (waybill.Type != InvoiceType.Sales)
            throw new BusinessRuleException("Yalnızca satış irsaliyesinden fatura oluşturulabilir.");

        if (waybill.Status != InvoiceStatus.Issued)
            throw new BusinessRuleException("Yalnızca depo onayı tamamlanmış irsaliyeden fatura oluşturulabilir.");

        var existing = await _invoiceRepository.GetBySourceWaybillIdAsync(waybillId);
        if (existing != null)
            throw new ConflictException("Bu irsaliye için zaten fatura oluşturulmuş.");

        var invoice = new Invoice
        {
            InvoiceNumber = InvoiceNumberGenerator.Create("SAT"),
            CustomerId = waybill.CustomerId,
            Type = InvoiceType.Sales,
            DocumentKind = DocumentKind.Invoice,
            Status = InvoiceStatus.Issued,
            IssueDate = DateTime.UtcNow,
            Description = string.IsNullOrWhiteSpace(waybill.Description)
                ? $"İrsaliye {waybill.InvoiceNumber} üzerinden faturalandırıldı."
                : waybill.Description,
            SourceWaybillId = waybill.Id,
            SubTotal = waybill.SubTotal,
            TaxTotal = waybill.TaxTotal,
            GrandTotal = waybill.GrandTotal,
            Lines = waybill.Lines.Select(l => new InvoiceLine
            {
                ProductId = l.ProductId,
                ProductName = l.ProductName,
                Quantity = l.Quantity,
                UnitPrice = l.UnitPrice,
                TaxAmount = l.TaxAmount,
                LineTotal = l.LineTotal,
                Taxes = l.Taxes.Select(t => new InvoiceLineTax
                {
                    TaxDefinitionId = t.TaxDefinitionId,
                    TaxName = t.TaxName,
                    TaxCode = t.TaxCode,
                    CalculationType = t.CalculationType,
                    AppliedValue = t.AppliedValue,
                    TaxAmount = t.TaxAmount
                }).ToList()
            }).ToList()
        };

        await _invoiceRepository.AddAsync(invoice);
        await _unitOfWork.SaveChangesAsync();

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

        if (invoice.DocumentKind == DocumentKind.Waybill)
        {
            var billing = await _invoiceRepository.GetBySourceWaybillIdAsync(id);
            if (billing != null)
                throw new BusinessRuleException("Bu irsaliyeden fatura oluşturulmuş; önce faturayı silin.");
        }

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

                await _lotStockService.ReverseAsync(product, movement);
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
        SourceWaybillId = i.SourceWaybillId,
        SourceWaybillNumber = i.SourceWaybill?.InvoiceNumber,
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
