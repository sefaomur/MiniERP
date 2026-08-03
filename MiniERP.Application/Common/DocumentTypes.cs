namespace MiniERP.Application.Common;

/// <summary>Belge tipi kodları (= numara öneki).</summary>
public static class DocumentTypes
{
    public const string PurchaseInvoice = "ALS";
    public const string PurchaseWaybill = "AIR";
    public const string SalesInvoice = "SAT";
    public const string SalesWaybill = "SIR";
    public const string SalesCreditNote = "SAD";
    public const string SalesDebitNote = "SBD";
    public const string PurchaseCreditNote = "AAD";
    public const string PurchaseDebitNote = "ABD";
    public const string SalesOrder = "SIP";
    public const string PurchaseOrder = "ASP";
    public const string ProductionOrder = "URE";
    public const string StockTransfer = "TRS";
    public const string Collection = "THS";
    public const string Payment = "ODM";
}

public static class AuditActions
{
    public const string Created = "Created";
    public const string Updated = "Updated";
    public const string Deleted = "Deleted";
    public const string Approved = "Approved";
    public const string Rejected = "Rejected";
    public const string Cancelled = "Cancelled";
    public const string Confirmed = "Confirmed";
    public const string Released = "Released";
    public const string Fulfilled = "Fulfilled";
    public const string Received = "Received";
    public const string StatusChanged = "StatusChanged";
    public const string ShortClosed = "ShortClosed";
    public const string Split = "Split";
    public const string Reversed = "Reversed";
}

public static class AuditEntityTypes
{
    public const string Invoice = "Invoice";
    public const string SalesOrder = "SalesOrder";
    public const string PurchaseOrder = "PurchaseOrder";
    public const string ProductionOrder = "ProductionOrder";
    public const string Payment = "Payment";
    public const string User = "User";
    public const string WorkCenter = "WorkCenter";
}
