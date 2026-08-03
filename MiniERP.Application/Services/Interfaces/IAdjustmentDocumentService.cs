using MiniERP.Application.DTOs.AdjustmentDocument;

namespace MiniERP.Application.Services.Interfaces;

public interface IAdjustmentDocumentService
{
    Task<AdjustmentDocumentDto> CreateAsync(CreateAdjustmentDocumentDto dto);
}
