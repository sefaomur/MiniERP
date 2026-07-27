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
        services.AddScoped<IDashboardService, DashboardService>();
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<ICategoryService, CategoryService>();
        services.AddScoped<IProductAttributeService, ProductAttributeService>();
        services.AddScoped<ICustomerProductPriceService, CustomerProductPriceService>();
        services.AddScoped<IInvoiceService, InvoiceService>();
        services.AddScoped<ITaxDefinitionService, TaxDefinitionService>();
        services.AddScoped<ITradeDocumentService, TradeDocumentService>();
        services.AddScoped<IBomService, BomService>();
        services.AddScoped<IOperationService, OperationService>();
        services.AddScoped<ISalesOrderService, SalesOrderService>();
        services.AddScoped<IProductionOrderService, ProductionOrderService>();
        services.AddScoped<ILotStockService, LotStockService>();


        // Yazdığımız tüm FluentValidation kurallarını otomatik bulup sisteme ekler
        services.AddValidatorsFromAssembly(typeof(DependencyInjection).Assembly);

        return services;
    }
}