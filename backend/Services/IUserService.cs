using trial.Contracts.Users;
using trial.Models;

namespace trial.Services
{
    public interface IUserService
    {
        Task<UserResponseDto?> GetUserByIdAsync(Guid id, Guid actorUserId);

        Task<IReadOnlyCollection<UserSummaryDto>> GetAllUsersAsync();

        Task<User> CreateUserAsync(CreateUserRequestDto request);

        Task<User?> AuthenticateUserAsync(string username, string password);

        Task<UserResponseDto> UpdateUserAsync(Guid id, UpdateUserRequestDto request, Guid actorUserId);

        Task DeleteUserAsync(Guid id, Guid actorUserId);
    }
}
