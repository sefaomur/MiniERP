namespace MiniERP.Domain.Common;

public interface ITenantProvider
{
    // Sisteme istek atan aktif kullanıcının hangi firmaya (TenantId) ait olduğunu dönecek.
    string GetTenantId();
}