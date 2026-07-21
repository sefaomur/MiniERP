using MiniERP.Domain.Entities;

namespace MiniERP.Application.Common.Interfaces;

public interface IBomRepository
{
    Task<Bom?> GetByProductIdAsync(Guid productId);
    Task<Bom?> GetByIdWithLinesAsync(Guid bomId);
    /// <summary>Returns product IDs that have this component in their BOM (for cycle detection).</summary>
    Task<IReadOnlyList<Guid>> GetParentProductIdsUsingComponentAsync(Guid componentProductId);
    Task AddAsync(Bom bom);
    void Remove(Bom bom);
    void RemoveLines(IEnumerable<BomLine> lines);
    void RemoveOperations(IEnumerable<BomOperation> operations);
}
