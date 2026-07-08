using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using MiniERP.Application.Common.Interfaces;
using MiniERP.Application.DTOs.Auth;
using MiniERP.Application.Services.Interfaces;
using MiniERP.Domain.Entities;
using BCrypt.Net;

namespace MiniERP.Application.Services;

public class AuthService : IAuthService
{
    private readonly IUserRepository _userRepository;
    private readonly IConfiguration _configuration; // appsettings ve Secret Manager'ı okumak için

    public AuthService(IUserRepository userRepository, IConfiguration configuration)
    {
        _userRepository = userRepository;
        _configuration = configuration;
    }

    public async Task<AuthResponseDto> RegisterAsync(RegisterDto dto)
    {
        var existingUser = await _userRepository.GetByEmailAsync(dto.Email);
        if (existingUser != null) throw new Exception("Bu e-posta adresi zaten kullanılıyor.");

        var user = new User
        {
            FullName = dto.FullName,
            Email = dto.Email,
            TenantId = dto.TenantId,
            Role = "Admin", // İlk kayıt olanı Admin yapıyoruz
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(dto.Password) // Şifreyi açık metin olarak DEĞİL, hashleyerek kaydediyoruz!
        };

        await _userRepository.AddAsync(user);
        await _userRepository.SaveChangesAsync();

        return GenerateToken(user);
    }

    public async Task<AuthResponseDto> LoginAsync(LoginDto dto)
    {
        var user = await _userRepository.GetByEmailAsync(dto.Email);
        if (user == null) throw new Exception("Kullanıcı bulunamadı.");

        // Veritabanındaki şifrelenmiş (hash) metin ile kullanıcının girdiği şifreyi karşılaştırıyoruz
        bool isPasswordValid = BCrypt.Net.BCrypt.Verify(dto.Password, user.PasswordHash);
        if (!isPasswordValid) throw new Exception("Hatalı şifre.");

        return GenerateToken(user);
    }

    // --- SİHİRLİ BÖLÜM: JWT TOKEN ÜRETİMİ ---
    private AuthResponseDto GenerateToken(User user)
    {
        // 1. Gizli kasamızdan şifremizi çekiyoruz
        var secretKey = _configuration["JwtSettings:Secret"];
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secretKey!));
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        // 2. Token'ın içine gömeceğimiz kullanıcı bilgileri (Claims)
        var claims = new[]
        {
            new Claim(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
            new Claim(JwtRegisteredClaimNames.Email, user.Email),
            new Claim("FullName", user.FullName),
            new Claim("TenantId", user.TenantId), // Multi-Tenant mimarimiz için en önemli parça!
            new Claim(ClaimTypes.Role, user.Role)
        };

        // 3. Token ayarları ve basılması
        var token = new JwtSecurityToken(
            issuer: _configuration["JwtSettings:Issuer"],
            audience: _configuration["JwtSettings:Audience"],
            claims: claims,
            expires: DateTime.Now.AddMinutes(double.Parse(_configuration["JwtSettings:ExpiryMinutes"]!)),
            signingCredentials: credentials);

        var tokenString = new JwtSecurityTokenHandler().WriteToken(token);

        return new AuthResponseDto
        {
            Token = tokenString,
            FullName = user.FullName,
            Role = user.Role,
            TenantId = user.TenantId
        };
    }
}