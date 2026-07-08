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
        // Token'ın içindeki "TenantId" mühürünü (Claim) okuyoruz
        var tenantId = _httpContextAccessor.HttpContext?.User?.FindFirst("TenantId")?.Value;
        
        // Eğer token yoksa (login olunmamışsa) şimdilik boş dönebilir, 
        // birazdan ekleyeceğimiz [Authorize] zaten yetkisiz girişi engelleyecek.
        return string.IsNullOrEmpty(tenantId) ? "default-tenant" : tenantId;
    }
}