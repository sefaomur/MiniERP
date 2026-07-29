namespace MiniERP.Application.DTOs.Dashboard;

public class DashboardKpiDto
{
    public int TotalProducts { get; set; }

    /// <summary>Stokun maliyet değeri (hareketli ortalama).</summary>
    public decimal TotalStockValue { get; set; }

    /// <summary>Aynı stokun liste satış fiyatıyla potansiyel hasılatı.</summary>
    public decimal TotalStockSalesValue { get; set; }
    public int TotalCustomers { get; set; }
    public int TotalSuppliers { get; set; }

    /// <summary>Açık satış faturalarının tahsil edilmeyen tutarı.</summary>
    public decimal TotalReceivables { get; set; }

    /// <summary>Açık alış faturalarının ödenmeyen tutarı.</summary>
    public decimal TotalPayables { get; set; }
    public int OpenReceivableCount { get; set; }
    public int OpenPayableCount { get; set; }
}