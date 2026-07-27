using MiniERP.Application.DTOs.User;

namespace MiniERP.Application.Services.Interfaces;

public interface IUserService
{
    Task<IReadOnlyList<UserDto>> GetAllAsync();
    Task<UserDto> CreateAsync(CreateUserDto dto);
    Task<UserDto> UpdateAsync(Guid id, UpdateUserDto dto);
    IReadOnlyList<string> GetAvailableRoles();
}
