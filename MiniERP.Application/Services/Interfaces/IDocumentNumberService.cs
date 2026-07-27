namespace MiniERP.Application.Services.Interfaces;

public interface IDocumentNumberService
{
    /// <summary>Sıradaki belge numarasını üretir: PREFIX-yyyy-000001</summary>
    Task<string> NextAsync(string documentType);
}
