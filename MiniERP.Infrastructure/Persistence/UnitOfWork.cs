using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using MiniERP.Application.Common.Exceptions;
using MiniERP.Application.Common.Interfaces;

namespace MiniERP.Infrastructure.Persistence;

public class UnitOfWork : IUnitOfWork
{
    private readonly ApplicationDbContext _context;
    private IDbContextTransaction? _transaction;
    private int _transactionDepth;

    public UnitOfWork(ApplicationDbContext context)
    {
        _context = context;
    }

    public bool HasActiveTransaction => _transaction != null;

    public async Task BeginTransactionAsync(CancellationToken cancellationToken = default)
    {
        if (_transaction == null)
            _transaction = await _context.Database.BeginTransactionAsync(cancellationToken);

        _transactionDepth++;
    }

    public async Task CommitTransactionAsync(CancellationToken cancellationToken = default)
    {
        if (_transaction == null)
            return;

        if (_transactionDepth > 1)
        {
            _transactionDepth--;
            return;
        }

        await _transaction.CommitAsync(cancellationToken);
        await _transaction.DisposeAsync();
        _transaction = null;
        _transactionDepth = 0;
    }

    public async Task RollbackTransactionAsync(CancellationToken cancellationToken = default)
    {
        if (_transaction == null)
        {
            _transactionDepth = 0;
            return;
        }

        await _transaction.RollbackAsync(cancellationToken);
        await _transaction.DisposeAsync();
        _transaction = null;
        _transactionDepth = 0;
    }

    public async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            // #region agent log
            AgentDebugLog("A,B,C,D", "UnitOfWork.SaveChanges:before", new
            {
                entries = _context.ChangeTracker.Entries()
                    .Where(e => e.State != EntityState.Unchanged && e.State != EntityState.Detached)
                    .Select(e => new
                    {
                        entity = e.Metadata.ClrType.Name,
                        state = e.State.ToString(),
                        id = e.Properties.FirstOrDefault(p => p.Metadata.Name == "Id")?.CurrentValue?.ToString(),
                        rowVersionOriginal = FormatBytes(e.Properties.FirstOrDefault(p => p.Metadata.Name == "RowVersion")?.OriginalValue),
                        rowVersionCurrent = FormatBytes(e.Properties.FirstOrDefault(p => p.Metadata.Name == "RowVersion")?.CurrentValue)
                    }).ToList()
            });
            // #endregion
            return await _context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException ex)
        {
            // #region agent log
            var conflicts = new List<object>();
            foreach (var entry in ex.Entries)
            {
                var databaseValues = await entry.GetDatabaseValuesAsync(cancellationToken);
                conflicts.Add(new
                {
                    entity = entry.Metadata.ClrType.Name,
                    state = entry.State.ToString(),
                    id = entry.Properties.FirstOrDefault(p => p.Metadata.Name == "Id")?.CurrentValue?.ToString(),
                    originalRowVersion = FormatBytes(entry.Properties.FirstOrDefault(p => p.Metadata.Name == "RowVersion")?.OriginalValue),
                    currentRowVersion = FormatBytes(entry.Properties.FirstOrDefault(p => p.Metadata.Name == "RowVersion")?.CurrentValue),
                    databaseRowVersion = FormatBytes(databaseValues?["RowVersion"]),
                    databaseExists = databaseValues != null
                });
            }
            AgentDebugLog("A,B,C,D", "UnitOfWork.SaveChanges:concurrency", new { conflicts });
            // #endregion
            throw new BusinessRuleException(
                "Kayıt başka bir işlem tarafından güncellendi. Lütfen tekrar deneyin.");
        }
    }

    // #region agent log
    private static string? FormatBytes(object? value) =>
        value is byte[] bytes ? Convert.ToHexString(bytes) : value?.ToString();

    private static void AgentDebugLog(string hypothesisId, string message, object data)
    {
        try
        {
            var payload = System.Text.Json.JsonSerializer.Serialize(new
            {
                sessionId = "6bb0c5",
                runId = "pre-fix",
                hypothesisId,
                location = "UnitOfWork.cs",
                message,
                data,
                timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()
            });
            File.AppendAllText(
                @"c:\Users\Sefa\Desktop\MiniERP\debug-6bb0c5.log",
                payload + Environment.NewLine);
        }
        catch { }
    }
    // #endregion
}
