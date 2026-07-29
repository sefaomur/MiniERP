using System.Data;
using System.Data.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using MiniERP.Application.Common.Interfaces;
using MiniERP.Application.Services.Interfaces;
using MiniERP.Domain.Common;
using MiniERP.Infrastructure.Persistence;

namespace MiniERP.Infrastructure.Services;

public class DocumentNumberService : IDocumentNumberService
{
    private readonly ApplicationDbContext _context;
    private readonly ITenantProvider _tenantProvider;

    public DocumentNumberService(ApplicationDbContext context, ITenantProvider tenantProvider)
    {
        _context = context;
        _tenantProvider = tenantProvider;
    }

    public async Task<string> NextAsync(string documentType)
    {
        if (string.IsNullOrWhiteSpace(documentType))
            throw new ArgumentException("Belge tipi zorunludur.", nameof(documentType));

        var tenantId = _tenantProvider.GetTenantId();
        var year = DateTime.UtcNow.Year;
        var type = documentType.Trim().ToUpperInvariant();

        await EnsureSequenceRowAsync(tenantId, type, year);
        var next = await AllocateNextAsync(tenantId, type, year);
        return $"{type}-{year}-{next:D6}";
    }

    private async Task EnsureSequenceRowAsync(string tenantId, string documentType, int year)
    {
        // UPDLOCK+HOLDLOCK, (TenantId, DocumentType, Year) benzersiz indeksi üzerinde
        // key-range kilidi alır; kilitsiz iki istek aynı anda IF NOT EXISTS'ten geçip
        // duplicate key hatasına düşüyordu.
        await _context.Database.ExecuteSqlInterpolatedAsync($@"
IF NOT EXISTS (
    SELECT 1 FROM DocumentSequences WITH (UPDLOCK, HOLDLOCK)
    WHERE TenantId = {tenantId} AND DocumentType = {documentType} AND [Year] = {year})
INSERT INTO DocumentSequences (Id, TenantId, DocumentType, [Year], LastNumber, CreatedAt, UpdatedAt)
VALUES ({Guid.NewGuid()}, {tenantId}, {documentType}, {year}, 0, SYSUTCDATETIME(), NULL)");
    }

    private async Task<int> AllocateNextAsync(string tenantId, string documentType, int year)
    {
        var connection = _context.Database.GetDbConnection();
        if (connection.State != ConnectionState.Open)
            await connection.OpenAsync();

        await using var cmd = connection.CreateCommand();
        cmd.Transaction = _context.Database.CurrentTransaction?.GetDbTransaction();
        cmd.CommandText = @"
UPDATE DocumentSequences
SET LastNumber = LastNumber + 1, UpdatedAt = SYSUTCDATETIME()
OUTPUT INSERTED.LastNumber
WHERE TenantId = @tenantId AND DocumentType = @documentType AND [Year] = @year";

        AddParam(cmd, "@tenantId", tenantId);
        AddParam(cmd, "@documentType", documentType);
        AddParam(cmd, "@year", year);

        var result = await cmd.ExecuteScalarAsync();
        if (result == null || result == DBNull.Value)
            throw new InvalidOperationException("Belge numarası üretilemedi.");

        return Convert.ToInt32(result);
    }

    private static void AddParam(DbCommand cmd, string name, object value)
    {
        var p = cmd.CreateParameter();
        p.ParameterName = name;
        p.Value = value;
        cmd.Parameters.Add(p);
    }
}
