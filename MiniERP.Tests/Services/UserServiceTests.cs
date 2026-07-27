using MiniERP.Application.Common;
using MiniERP.Application.Common.Exceptions;
using MiniERP.Application.Common.Interfaces;
using MiniERP.Application.DTOs.User;
using MiniERP.Application.Services;
using MiniERP.Application.Services.Interfaces;
using MiniERP.Domain.Common;
using MiniERP.Domain.Entities;
using Moq;

namespace MiniERP.Tests.Services;

public class UserServiceTests
{
    private readonly Mock<IUserRepository> _userRepo = new();
    private readonly Mock<ITenantProvider> _tenant = new();
    private readonly Mock<ICurrentUserService> _current = new();
    private readonly Mock<IAuditService> _audit = new();

    private UserService CreateService()
    {
        _tenant.Setup(t => t.GetTenantId()).Returns("tenant-1");
        _audit.Setup(a => a.LogAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<Guid?>(), It.IsAny<string?>(), It.IsAny<string>()))
            .Returns(Task.CompletedTask);
        return new(_userRepo.Object, _tenant.Object, _current.Object, _audit.Object);
    }

    [Fact]
    public async Task CreateAsync_InvalidRole_Throws()
    {
        var service = CreateService();
        await Assert.ThrowsAsync<BusinessRuleException>(() => service.CreateAsync(new CreateUserDto
        {
            FullName = "A",
            Email = "a@b.com",
            Password = "secret1",
            Role = "Hacker"
        }));
    }

    [Fact]
    public async Task CreateAsync_Valid_AddsUserInTenant()
    {
        _userRepo.Setup(r => r.GetByEmailAsync("x@y.com")).ReturnsAsync((User?)null);
        User? added = null;
        _userRepo.Setup(r => r.AddAsync(It.IsAny<User>()))
            .Callback<User>(u => added = u)
            .Returns(Task.CompletedTask);
        _userRepo.Setup(r => r.SaveChangesAsync()).ReturnsAsync(true);

        var service = CreateService();
        var result = await service.CreateAsync(new CreateUserDto
        {
            FullName = "Depocu",
            Email = "x@y.com",
            Password = "secret1",
            Role = RoleNames.Warehouse
        });

        Assert.Equal(RoleNames.Warehouse, result.Role);
        Assert.NotNull(added);
        Assert.Equal("tenant-1", added!.TenantId);
        Assert.True(added.IsActive);
    }

    [Fact]
    public async Task UpdateAsync_CannotDeactivateLastAdmin()
    {
        var adminId = Guid.NewGuid();
        _userRepo.Setup(r => r.GetByIdAsync(adminId)).ReturnsAsync(new User
        {
            Id = adminId,
            Role = RoleNames.Admin,
            IsActive = true,
            FullName = "Admin",
            Email = "a@t.com"
        });
        _userRepo.Setup(r => r.CountActiveAdminsAsync()).ReturnsAsync(1);
        _current.Setup(c => c.UserId).Returns(Guid.NewGuid());

        var service = CreateService();
        await Assert.ThrowsAsync<BusinessRuleException>(() => service.UpdateAsync(adminId, new UpdateUserDto
        {
            FullName = "Admin",
            Role = RoleNames.Admin,
            IsActive = false
        }));
    }

    [Fact]
    public async Task UpdateAsync_CannotDeactivateSelf()
    {
        var id = Guid.NewGuid();
        _current.Setup(c => c.UserId).Returns(id);
        _userRepo.Setup(r => r.GetByIdAsync(id)).ReturnsAsync(new User
        {
            Id = id,
            Role = RoleNames.Sales,
            IsActive = true,
            FullName = "Me",
            Email = "me@t.com"
        });

        var service = CreateService();
        await Assert.ThrowsAsync<BusinessRuleException>(() => service.UpdateAsync(id, new UpdateUserDto
        {
            FullName = "Me",
            Role = RoleNames.Sales,
            IsActive = false
        }));
    }
}
