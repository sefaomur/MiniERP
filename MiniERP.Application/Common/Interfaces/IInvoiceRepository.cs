using MiniERP.Domain.Entities;
using MiniERP.Domain.Enums;

namespace MiniERP.Application.Common.Interfaces;

public interface IInvoiceRepository
{
    Task<IEnumerable<Invoice>> GetAllAsync();
    Task<Invoice?> GetByIdAsync(Guid id);
    Task AddAsync(Invoice invoice);
    void Delete(Invoice invoice);
    Task<Invoice?> GetBySourceWaybillIdAsync(Guid waybillId);

    /// <summary>Cariye ait mali faturalar (irsaliyeler hariç, taslaklar dahil).</summary>
    Task<IReadOnlyList<Invoice>> GetByCustomerAsync(Guid customerId);

    /// <summary>Cariye ait fatura, irsaliye ve dekontların tamamı; belge zinciri için.</summary>
    Task<IReadOnlyList<Invoice>> GetDocumentsByCustomerAsync(Guid customerId);

    /// <summary>Kalanı olan faturalar; en eski tarihli önce.</summary>
    Task<IReadOnlyList<Invoice>> GetOpenByCustomerAsync(Guid customerId, InvoiceType type);

    /// <summary>Tüm carilerde kalanı olan faturalar (yaşlandırma için).</summary>
    Task<IReadOnlyList<Invoice>> GetOpenAsync(InvoiceType type);

    Task<bool> ExternalNumberExistsAsync(Guid customerId, string externalInvoiceNumber, DocumentKind documentKind);

    /// <summary>Cariye bağlı herhangi bir belge (irsaliye dahil) var mı.</summary>
    Task<bool> AnyForCustomerAsync(Guid customerId);

    Task<bool> SaveChangesAsync();
}
