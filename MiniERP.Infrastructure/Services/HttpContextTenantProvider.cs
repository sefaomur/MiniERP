using Microsoft.AspNetCore.Http;
using MiniERP.Domain.Common;

namespace MiniERP.Infrastructure.Services;

public class HttpContextTenantProvider : ITenantProvider
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    public HttpContextTenantProvider(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    public string GetTenantId()
    {
        // HTTP isteğinin başlıklarından (Headers) "X-Tenant-Id" değerini oku
        var httpContext = _httpContextAccessor.HttpContext;
        if (httpContext != null && httpContext.Request.Headers.TryGetValue("X-Tenant-Id", out var tenantId))
        {
            return tenantId.ToString();
        }

        // Eğer henüz giriş yapılmamışsa veya header boşsa sistemin patlamaması için varsayılan bir değer dönüyoruz
        return "default-tenant";
    }
}