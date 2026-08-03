namespace MiniERP.Domain.Enums;

public enum CustomerType
{
    Customer = 1, // Müşteri (Ürün sattıklarımız)
    Supplier = 2, // Tedarikçi (Ürün aldıklarımız)
    Both = 3      // Aynı cariyle hem satış hem satın alma yapılır
}