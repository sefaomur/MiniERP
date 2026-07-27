using MiniERP.Application.Common;
using MiniERP.Application.Common.Exceptions;
using MiniERP.Application.Common.Interfaces;
using MiniERP.Application.DTOs.User;
using MiniERP.Application.Services.Interfaces;
using MiniERP.Domain.Common;
using MiniERP.Domain.Entities;

namespace MiniERP.Application.Services;

public class UserService : IUserService
{
    private readonly IUserRepository _userRepository;
    private readonly ITenantProvider _tenantProvider;
    private readonly ICurrentUserService _currentUser;
    private readonly IAuditService _auditService;

    public UserService(
        IUserRepository userRepository,
        ITenantProvider tenantProvider,
        ICurrentUserService currentUser,
        IAuditService auditService)
    {
        _userRepository = userRepository;
        _tenantProvider = tenantProvider;
        _currentUser = currentUser;
        _auditService = auditService;
    }

    public async Task<IReadOnlyList<UserDto>> GetAllAsync()
    {
        var users = await _userRepository.GetAllAsync();
        return users.Select(Map).ToList();
    }

    public async Task<UserDto> CreateAsync(CreateUserDto dto)
    {
        if (!RoleNames.IsValid(dto.Role))
            throw new BusinessRuleException($"Geçersiz rol: {dto.Role}");

        var existing = await _userRepository.GetByEmailAsync(dto.Email.Trim());
        if (existing != null)
            throw new ConflictException("Bu e-posta adresi zaten kullanılıyor.");

        var user = new User
        {
            FullName = dto.FullName.Trim(),
            Email = dto.Email.Trim().ToLowerInvariant(),
            TenantId = _tenantProvider.GetTenantId(),
            Role = dto.Role,
            IsActive = true,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(dto.Password)
        };

        await _userRepository.AddAsync(user);
        await _auditService.LogAsync(
            AuditActions.Created,
            AuditEntityTypes.User,
            user.Id,
            user.Email,
            $"Kullanıcı eklendi: {user.Role}");
        await _userRepository.SaveChangesAsync();
        return Map(user);
    }

    public async Task<UserDto> UpdateAsync(Guid id, UpdateUserDto dto)
    {
        if (!RoleNames.IsValid(dto.Role))
            throw new BusinessRuleException($"Geçersiz rol: {dto.Role}");

        var user = await _userRepository.GetByIdAsync(id)
            ?? throw new NotFoundException("Kullanıcı bulunamadı.");

        var wasActiveAdmin = user.IsActive && user.Role == RoleNames.Admin;
        var willBeActiveAdmin = dto.IsActive && dto.Role == RoleNames.Admin;

        if (wasActiveAdmin && !willBeActiveAdmin)
        {
            var adminCount = await _userRepository.CountActiveAdminsAsync();
            if (adminCount <= 1)
                throw new BusinessRuleException("Tenant’ta en az bir aktif Admin kalmalıdır.");
        }

        if (_currentUser.UserId == id && !dto.IsActive)
            throw new BusinessRuleException("Kendi hesabınızı pasifleştiremezsiniz.");

        if (_currentUser.UserId == id && dto.Role != RoleNames.Admin && user.Role == RoleNames.Admin)
        {
            var adminCount = await _userRepository.CountActiveAdminsAsync();
            if (adminCount <= 1)
                throw new BusinessRuleException("Son Admin kendi rolünü değiştiremez.");
        }

        user.FullName = dto.FullName.Trim();
        user.Role = dto.Role;
        user.IsActive = dto.IsActive;
        user.UpdatedAt = DateTime.UtcNow;

        _userRepository.Update(user);
        await _auditService.LogAsync(
            AuditActions.Updated,
            AuditEntityTypes.User,
            user.Id,
            user.Email,
            $"Kullanıcı güncellendi: {user.Role}, aktif={user.IsActive}");
        await _userRepository.SaveChangesAsync();
        return Map(user);
    }

    public IReadOnlyList<string> GetAvailableRoles() => RoleNames.All;

    private static UserDto Map(User u) => new()
    {
        Id = u.Id,
        FullName = u.FullName,
        Email = u.Email,
        Role = u.Role,
        IsActive = u.IsActive,
        CreatedAt = u.CreatedAt
    };
}
