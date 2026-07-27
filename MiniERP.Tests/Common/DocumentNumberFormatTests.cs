using MiniERP.Application.Common;

namespace MiniERP.Tests.Common;

public class DocumentNumberFormatTests
{
    [Theory]
    [InlineData(1, "SAT-2026-000001")]
    [InlineData(42, "SAT-2026-000042")]
    [InlineData(100000, "SAT-2026-100000")]
    public void Format_MatchesProfessionalPattern(int n, string expected)
    {
        var formatted = $"{DocumentTypes.SalesInvoice}-2026-{n:D6}";
        Assert.Equal(expected, formatted);
    }
}
