using MiniERP.Application.Common;
using MiniERP.Application.Common.Exceptions;
using MiniERP.Application.Common.Interfaces;
using MiniERP.Application.DTOs.SalesOrder;
using MiniERP.Application.DTOs.TradeDocument;
using MiniERP.Application.Services.Interfaces;
using MiniERP.Domain.Entities;
using MiniERP.Domain.Enums;

namespace MiniERP.Application.Services;

public class SalesOrderService : ISalesOrderService
{
    private readonly ISalesOrderRepository _orderRepository;
    private readonly ICustomerRepository _customerRepository;
    private readonly IProductRepository _productRepository;
    private readonly IBomRepository _bomRepository;
    private readonly ITradeDocumentService _tradeDocumentService;
    private readonly IUnitOfWork _unitOfWork;

    public SalesOrderService(
        ISalesOrderRepository orderRepository,
        ICustomerRepository customerRepository,
        IProductRepository productRepository,
        IBomRepository bomRepository,
        ITradeDocumentService tradeDocumentService,
        IUnitOfWork unitOfWork)
    {
        _orderRepository = orderRepository;
        _customerRepository = customerRepository;
        _productRepository = productRepository;
        _bomRepository = bomRepository;
        _tradeDocumentService = tradeDocumentService;
        _unitOfWork = unitOfWork;
    }

    public async Task<IReadOnlyList<SalesOrderDto>> GetAllAsync()
    {
        var orders = await _orderRepository.GetAllAsync();
        return orders.Select(MapToDto).ToList();
    }

    public async Task<SalesOrderDto?> GetByIdAsync(Guid id)
    {
        var order = await _orderRepository.GetByIdAsync(id);
        return order == null ? null : MapToDto(order);
    }

    public async Task<SalesOrderDto> CreateAsync(CreateSalesOrderDto dto)
    {
        await ValidateCustomerAsync(dto.CustomerId);
        var lines = await BuildLinesAsync(dto.Lines);

        var order = new SalesOrder
        {
            OrderNumber = InvoiceNumberGenerator.Create("SIP"),
            CustomerId = dto.CustomerId,
            OrderDate = dto.OrderDate?.ToUniversalTime() ?? DateTime.UtcNow,
            Status = SalesOrderStatus.Draft,
            Description = dto.Description,
            Lines = lines
        };

        await _orderRepository.AddAsync(order);
        await _unitOfWork.SaveChangesAsync();

        return await GetByIdAsync(order.Id)
            ?? throw new NotFoundException("Sipariş oluşturulamadı.");
    }

    public async Task<SalesOrderDto> UpdateAsync(Guid id, UpdateSalesOrderDto dto)
    {
        var order = await _orderRepository.GetByIdAsync(id)
            ?? throw new NotFoundException("Sipariş bulunamadı.");

        if (order.Status != SalesOrderStatus.Draft)
            throw new BusinessRuleException("Yalnızca taslak siparişler güncellenebilir.");

        await ValidateCustomerAsync(dto.CustomerId);
        var lines = await BuildLinesAsync(dto.Lines);

        order.CustomerId = dto.CustomerId;
        order.OrderDate = dto.OrderDate.ToUniversalTime();
        order.Description = dto.Description;

        _orderRepository.RemoveLines(order.Lines.ToList());
        order.Lines.Clear();
        await _unitOfWork.SaveChangesAsync();

        foreach (var line in lines)
        {
            line.SalesOrderId = order.Id;
            order.Lines.Add(line);
        }

        await _unitOfWork.SaveChangesAsync();
        return await GetByIdAsync(order.Id)
            ?? throw new NotFoundException("Sipariş güncellenemedi.");
    }

    public async Task DeleteAsync(Guid id)
    {
        var order = await _orderRepository.GetByIdAsync(id)
            ?? throw new NotFoundException("Sipariş bulunamadı.");

        if (order.Status != SalesOrderStatus.Draft)
            throw new BusinessRuleException("Yalnızca taslak siparişler silinebilir.");

        _orderRepository.Remove(order);
        await _unitOfWork.SaveChangesAsync();
    }

    public async Task<SalesOrderDto> ConfirmAsync(Guid id)
    {
        var order = await _orderRepository.GetByIdAsync(id)
            ?? throw new NotFoundException("Sipariş bulunamadı.");

        if (order.Status != SalesOrderStatus.Draft)
            throw new BusinessRuleException("Yalnızca taslak siparişler onaylanabilir.");
        if (order.Lines.Count == 0)
            throw new BusinessRuleException("Siparişte en az bir satır olmalıdır.");

        order.Status = SalesOrderStatus.Confirmed;
        await _unitOfWork.SaveChangesAsync();
        return MapToDto(order);
    }

    public async Task<SalesOrderDto> CancelAsync(Guid id)
    {
        var order = await _orderRepository.GetByIdAsync(id)
            ?? throw new NotFoundException("Sipariş bulunamadı.");

        if (order.Status == SalesOrderStatus.Cancelled)
            throw new BusinessRuleException("Sipariş zaten iptal edilmiş.");
        if (order.Status == SalesOrderStatus.Fulfilled)
            throw new BusinessRuleException("Sevk edilmiş sipariş iptal edilemez.");

        order.Status = SalesOrderStatus.Cancelled;
        await _unitOfWork.SaveChangesAsync();
        return MapToDto(order);
    }

    public async Task<SalesOrderDto> FulfillAsync(Guid id)
    {
        var order = await _orderRepository.GetByIdAsync(id)
            ?? throw new NotFoundException("Sipariş bulunamadı.");

        if (order.Status != SalesOrderStatus.Confirmed)
            throw new BusinessRuleException("Yalnızca onaylı siparişler sevk edilebilir.");
        if (order.FulfilledInvoiceId.HasValue)
            throw new BusinessRuleException("Bu sipariş zaten sevk edilmiş.");
        if (order.Lines.Count == 0)
            throw new BusinessRuleException("Siparişte en az bir satır olmalıdır.");

        var document = await _tradeDocumentService.CreateSalesDocumentAsync(new CreateSalesDocumentDto
        {
            CustomerId = order.CustomerId,
            DocumentKind = DocumentKind.Waybill,
            IssueDate = DateTime.UtcNow,
            Description = string.IsNullOrWhiteSpace(order.Description)
                ? $"Sipariş {order.OrderNumber}"
                : $"Sipariş {order.OrderNumber}: {order.Description}",
            Lines = order.Lines.Select(l => new CreateTradeDocumentLineDto
            {
                ProductId = l.ProductId,
                Quantity = l.Quantity,
                UnitPrice = l.UnitPrice,
                Taxes = []
            }).ToList()
        });

        order.FulfilledInvoiceId = document.InvoiceId;
        order.Status = SalesOrderStatus.Fulfilled;
        await _unitOfWork.SaveChangesAsync();

        return await GetByIdAsync(order.Id)
            ?? throw new NotFoundException("Sipariş sevk sonrası okunamadı.");
    }

    public async Task<SalesOrderAvailabilityDto> GetAvailabilityAsync(Guid id)
    {
        var order = await _orderRepository.GetByIdAsync(id)
            ?? throw new NotFoundException("Sipariş bulunamadı.");

        var lines = new List<SalesOrderAvailabilityLineDto>();
        foreach (var line in order.Lines)
        {
            var product = line.Product
                ?? await _productRepository.GetByIdAsync(line.ProductId)
                ?? throw new NotFoundException($"Ürün bulunamadı: {line.ProductId}");

            var stock = product.CurrentStock;
            var shortage = Math.Max(0, line.Quantity - stock);
            var bom = await _bomRepository.GetByProductIdAsync(product.Id);
            var canProduce = shortage > 0
                && bom != null
                && (product.ProductType is ProductType.SemiFinished or ProductType.Finished);

            SuggestedStockAction action;
            if (shortage <= 0)
                action = SuggestedStockAction.None;
            else if (canProduce)
                action = SuggestedStockAction.PurchaseOrProduce;
            else
                action = SuggestedStockAction.Purchase;

            lines.Add(new SalesOrderAvailabilityLineDto
            {
                ProductId = product.Id,
                ProductName = product.Name,
                Sku = product.Sku,
                OrderedQty = line.Quantity,
                CurrentStock = stock,
                ShortageQty = shortage,
                CanProduce = canProduce,
                SuggestedAction = action
            });
        }

        return new SalesOrderAvailabilityDto
        {
            SalesOrderId = order.Id,
            Lines = lines
        };
    }

    private async Task ValidateCustomerAsync(Guid customerId)
    {
        var customer = await _customerRepository.GetByIdAsync(customerId);
        if (customer == null)
            throw new NotFoundException("Cari bulunamadı.");
    }

    private async Task<List<SalesOrderLine>> BuildLinesAsync(List<UpsertSalesOrderLineDto> lineDtos)
    {
        if (lineDtos == null || lineDtos.Count == 0)
            throw new BusinessRuleException("Sipariş en az bir satır içermelidir.");

        var lines = new List<SalesOrderLine>();
        foreach (var lineDto in lineDtos)
        {
            if (lineDto.Quantity <= 0)
                throw new BusinessRuleException("Miktar 0'dan büyük olmalıdır.");
            if (lineDto.UnitPrice < 0)
                throw new BusinessRuleException("Birim fiyat negatif olamaz.");

            var product = await _productRepository.GetByIdAsync(lineDto.ProductId)
                ?? throw new NotFoundException($"Ürün bulunamadı: {lineDto.ProductId}");

            if (product.Variants.Count > 0)
                throw new BusinessRuleException(
                    $"'{product.Name}' varyantlı ana üründür. Siparişe varyant seçiniz.");

            lines.Add(new SalesOrderLine
            {
                ProductId = product.Id,
                Quantity = lineDto.Quantity,
                UnitPrice = lineDto.UnitPrice
            });
        }

        return lines;
    }

    private static SalesOrderDto MapToDto(SalesOrder order) => new()
    {
        Id = order.Id,
        OrderNumber = order.OrderNumber,
        CustomerId = order.CustomerId,
        CustomerName = order.Customer?.Name ?? "Bilinmiyor",
        OrderDate = order.OrderDate,
        Status = order.Status,
        Description = order.Description,
        FulfilledInvoiceId = order.FulfilledInvoiceId,
        FulfilledInvoiceNumber = order.FulfilledInvoice?.InvoiceNumber,
        Lines = order.Lines.Select(l => new SalesOrderLineDto
        {
            Id = l.Id,
            ProductId = l.ProductId,
            ProductName = l.Product?.Name ?? "Bilinmiyor",
            Sku = l.Product?.Sku ?? "",
            Quantity = l.Quantity,
            UnitPrice = l.UnitPrice,
            LineTotal = l.Quantity * l.UnitPrice
        }).ToList()
    };
}
