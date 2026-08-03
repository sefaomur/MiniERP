using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using MiniERP.Application.Services;
using MiniERP.Application.Services.Interfaces;

namespace MiniERP.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        // Servisimizi sisteme kaydediyoruz
        services.AddScoped<IProductService, ProductService>();
        services.AddScoped<IStockMovementService, StockMovementService>();
        services.AddScoped<ICustomerService, CustomerService>();
        services.AddScoped<ICustomerAccountService, CustomerAccountService>();
        services.AddScoped<IDashboardService, DashboardService>();
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<ICategoryService, CategoryService>();
        services.AddScoped<IProductAttributeService, ProductAttributeService>();
        services.AddScoped<ICustomerProductPriceService, CustomerProductPriceService>();
        services.AddScoped<IInvoiceService, InvoiceService>();
        services.AddScoped<ITaxDefinitionService, TaxDefinitionService>();
        services.AddScoped<ITaxDefaultsService, TaxDefaultsService>();
        services.AddScoped<ITradeDocumentService, TradeDocumentService>();
        services.AddScoped<IAdjustmentDocumentService, AdjustmentDocumentService>();
        services.AddScoped<IBomService, BomService>();
        services.AddScoped<IOperationService, OperationService>();
        services.AddScoped<ISalesOrderService, SalesOrderService>();
        services.AddScoped<IPurchaseOrderService, PurchaseOrderService>();
        services.AddScoped<IProductionOrderService, ProductionOrderService>();
        services.AddScoped<IPlanningService, PlanningService>();
        services.AddScoped<IPaymentService, PaymentService>();
        services.AddScoped<ITreasuryAccountService, TreasuryAccountService>();
        services.AddScoped<IAccountReconciliationService, AccountReconciliationService>();
        services.AddScoped<IReportService, ReportService>();
        services.AddScoped<ILotStockService, LotStockService>();
        services.AddScoped<IUserService, UserService>();
        services.AddScoped<IWarehouseService, WarehouseService>();
        services.AddScoped<IStockTransferService, StockTransferService>();
        services.AddScoped<IWorkCenterService, WorkCenterService>();

        // Yazdığımız tüm FluentValidation kurallarını otomatik bulup sisteme ekler
        services.AddValidatorsFromAssembly(typeof(DependencyInjection).Assembly);

        return services;
    }
}