using MiniERP.Application.DTOs.Planning;

namespace MiniERP.Application.Services.Interfaces;

public interface IPlanningService
{
    /// <summary>
    /// Taslak/onaylı satış siparişlerindeki ATP eksiklerini BOM patlatarak
    /// üretim / satın alma önerilerine dönüştürür (tek seviyeli zaman yok).
    /// </summary>
    Task<PlanningResultDto> GetSuggestionsAsync();
}
