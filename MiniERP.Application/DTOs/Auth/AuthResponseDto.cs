namespace MiniERP.Application.DTOs.Auth;

public class AuthResponseDto
{
    public string Token { get; set; } = string.Empty; // Üretilen JWT
    public string FullName { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
    public string TenantId { get; set; } = string.Empty;
}