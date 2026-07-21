using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using MiniERP.Infrastructure.Services;
using Moq;

namespace MiniERP.Tests.Infrastructure;

public class HttpContextTenantProviderTests
{
    [Fact]
    public void GetTenantId_ReturnsTenantFromJwtClaim()
    {
        var httpContext = new DefaultHttpContext();
        httpContext.User = new ClaimsPrincipal(new ClaimsIdentity(new[]
        {
            new Claim("TenantId", "tenant-abc"),
            new Claim(ClaimTypes.Role, "Admin")
        }, "Bearer"));

        var accessor = new Mock<IHttpContextAccessor>();
        accessor.Setup(a => a.HttpContext).Returns(httpContext);

        var provider = new HttpContextTenantProvider(accessor.Object);

        Assert.Equal("tenant-abc", provider.GetTenantId());
    }

    [Fact]
    public void GetTenantId_Unauthenticated_ReturnsDefaultTenant()
    {
        var accessor = new Mock<IHttpContextAccessor>();
        accessor.Setup(a => a.HttpContext).Returns(new DefaultHttpContext());

        var provider = new HttpContextTenantProvider(accessor.Object);

        Assert.Equal("default-tenant", provider.GetTenantId());
    }

    [Fact]
    public void GetTenantId_AuthenticatedWithoutClaim_Throws()
    {
        var httpContext = new DefaultHttpContext();
        httpContext.User = new ClaimsPrincipal(new ClaimsIdentity(new[]
        {
            new Claim(ClaimTypes.Role, "Admin")
        }, "Bearer"));

        var accessor = new Mock<IHttpContextAccessor>();
        accessor.Setup(a => a.HttpContext).Returns(httpContext);

        var provider = new HttpContextTenantProvider(accessor.Object);

        Assert.Throws<InvalidOperationException>(() => provider.GetTenantId());
    }

    [Fact]
    public void GetTenantId_Authenticated_IgnoresXTenantIdHeader()
    {
        var httpContext = new DefaultHttpContext();
        httpContext.User = new ClaimsPrincipal(new ClaimsIdentity(new[]
        {
            new Claim("TenantId", "tenant-from-jwt")
        }, "Bearer"));
        httpContext.Request.Headers["X-Tenant-Id"] = "spoofed-tenant";

        var accessor = new Mock<IHttpContextAccessor>();
        accessor.Setup(a => a.HttpContext).Returns(httpContext);

        var provider = new HttpContextTenantProvider(accessor.Object);

        Assert.Equal("tenant-from-jwt", provider.GetTenantId());
    }
}
