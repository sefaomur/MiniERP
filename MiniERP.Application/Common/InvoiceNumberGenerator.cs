namespace MiniERP.Application.Common;

public static class InvoiceNumberGenerator
{
    /// <summary>
    /// Race-safe unique document number (prefix-year-random). Unique index remains the final guard.
    /// </summary>
    public static string Create(string prefix) =>
        $"{prefix}-{DateTime.UtcNow:yyyy}-{Guid.NewGuid().ToString("N")[..8].ToUpperInvariant()}";
}
