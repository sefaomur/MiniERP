using MiniERP.Application.DTOs.TradeDocument;

namespace MiniERP.Application.Services.Interfaces;

public interface ITradeDocumentService
{
    Task<TradeDocumentDto> CreatePurchaseDocumentAsync(CreatePurchaseDocumentDto dto);
    Task<TradeDocumentDto> CreateSalesDocumentAsync(CreateSalesDocumentDto dto);
}
