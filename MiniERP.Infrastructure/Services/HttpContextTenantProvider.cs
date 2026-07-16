using System.Security.Claims;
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
        var httpContext = _httpContextAccessor.HttpContext;

        if (httpContext?.User?.Identity?.IsAuthenticated == true)
        {
            var tenantClaim = httpContext.User.FindFirst("TenantId")?.Value
                ?? httpContext.User.FindFirst(ClaimTypes.GroupSid)?.Value;
            if (!string.IsNullOrWhiteSpace(tenantClaim))
                return tenantClaim;
        }

        if (httpContext != null && httpContext.Request.Headers.TryGetValue("X-Tenant-Id", out var tenantId)
            && !string.IsNullOrWhiteSpace(tenantId))
        {
            return tenantId.ToString();
        }

        return "default-tenant";
    }
}