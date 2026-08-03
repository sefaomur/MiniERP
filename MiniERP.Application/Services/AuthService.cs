using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using MiniERP.Application.Common;
using MiniERP.Application.Common.Exceptions;
using MiniERP.Application.Common.Interfaces;
using MiniERP.Application.DTOs.Auth;
using MiniERP.Application.Services.Interfaces;
using MiniERP.Domain.Entities;
using MiniERP.Domain.Enums;

namespace MiniERP.Application.Services;

public class AuthService : IAuthService
{
    private readonly IUserRepository _userRepository;
    private readonly ITaxDefinitionRepository _taxDefinitionRepository;
    private readonly IWarehouseRepository _warehouseRepository;
    private readonly ITreasuryAccountRepository _treasuryAccountRepository;
    private readonly IConfiguration _configuration;

    public AuthService(
        IUserRepository userRepository,
        ITaxDefinitionRepository taxDefinitionRepository,
        IWarehouseRepository warehouseRepository,
        ITreasuryAccountRepository treasuryAccountRepository,
        IConfiguration configuration)
    {
        _userRepository = userRepository;
        _taxDefinitionRepository = taxDefinitionRepository;
        _warehouseRepository = warehouseRepository;
        _treasuryAccountRepository = treasuryAccountRepository;
        _configuration = configuration;
    }

    public async Task<AuthResponseDto> RegisterAsync(RegisterDto dto)
    {
        var existingUser = await _userRepository.GetByEmailAsync(dto.Email);
        if (existingUser != null)
            throw new ConflictException("Bu e-posta adresi zaten kullanılıyor.");

        var user = new User
        {
            FullName = dto.FullName,
            Email = dto.Email.Trim().ToLowerInvariant(),
            TenantId = Guid.NewGuid().ToString(),
            Role = RoleNames.Admin,
            IsActive = true,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(dto.Password)
        };

        await _userRepository.AddAsync(user);
        await _taxDefinitionRepository.AddAsync(new TaxDefinition
        {
            TenantId = user.TenantId,
            Name = "KDV",
            Code = "KDV",
            CalculationType = TaxCalculationType.Percentage,
            DefaultValue = 20,
            Applicability = TaxApplicability.Both,
            IsDefault = true,
            IsActive = true
        });
        await _warehouseRepository.AddAsync(new Warehouse
        {
            TenantId = user.TenantId,
            Code = "ANA",
            Name = "Ana Depo",
            IsDefault = true,
            IsActive = true
        });
        await _treasuryAccountRepository.AddAsync(new TreasuryAccount
        {
            TenantId = user.TenantId,
            Name = "Kasa",
            Type = TreasuryAccountType.Cash,
            IsActive = true
        });
        await _treasuryAccountRepository.AddAsync(new TreasuryAccount
        {
            TenantId = user.TenantId,
            Name = "Banka",
            Type = TreasuryAccountType.Bank,
            IsActive = true
        });
        await _userRepository.SaveChangesAsync();

        return GenerateToken(user);
    }

    public async Task<AuthResponseDto> LoginAsync(LoginDto dto)
    {
        var user = await _userRepository.GetByEmailAsync(dto.Email.Trim());
        if (user == null)
            throw new UnauthorizedAppException("Kullanıcı bulunamadı.");

        if (!user.IsActive)
            throw new UnauthorizedAppException("Hesabınız pasif. Yöneticinize başvurun.");

        var isPasswordValid = BCrypt.Net.BCrypt.Verify(dto.Password, user.PasswordHash);
        if (!isPasswordValid)
            throw new UnauthorizedAppException("Hatalı şifre.");

        return GenerateToken(user);
    }

    private AuthResponseDto GenerateToken(User user)
    {
        var secretKey = _configuration["JwtSettings:Secret"]
            ?? throw new InvalidOperationException("JWT secret yapılandırması bulunamadı.");

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secretKey));
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var claims = new[]
        {
            new Claim(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
            new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new Claim(JwtRegisteredClaimNames.Email, user.Email),
            new Claim("FullName", user.FullName),
            new Claim("TenantId", user.TenantId),
            new Claim(ClaimTypes.Role, user.Role)
        };

        var token = new JwtSecurityToken(
            issuer: _configuration["JwtSettings:Issuer"],
            audience: _configuration["JwtSettings:Audience"],
            claims: claims,
            expires: DateTime.UtcNow.AddMinutes(double.Parse(_configuration["JwtSettings:ExpiryMinutes"]!)),
            signingCredentials: credentials);

        return new AuthResponseDto
        {
            Token = new JwtSecurityTokenHandler().WriteToken(token),
            FullName = user.FullName,
            Role = user.Role,
            TenantId = user.TenantId
        };
    }
}
