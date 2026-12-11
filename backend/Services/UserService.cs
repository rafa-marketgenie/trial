using trial.Contracts.Users;
using trial.Models;
using trial.Repositories;
using trial.Utils;

namespace trial.Services
{
    public class UserService : IUserService
    {
        private readonly IUserRepository _userRepository;

        public UserService(IUserRepository userRepository)
        {
            _userRepository = userRepository;
        }

        public async Task<UserResponseDto?> GetUserByIdAsync(Guid id, Guid actorUserId)
        {
            var user = await _userRepository.GetByIdAsync(id);
            if (user == null) return null;

            return new UserResponseDto
            {
                Id = user.Id,
                Username = user.Username,
                Email = id == actorUserId ? user.Email : null,
                CreatedAt = user.CreatedAt
            };
        }

        public async Task<IReadOnlyCollection<UserSummaryDto>> GetAllUsersAsync()
        {
            var users = await _userRepository.GetAllAsync();
            return users.Select(u => new UserSummaryDto{
                Id = u.Id,
                Username = u.Username
            }).ToList();
        }

        public async Task<User> CreateUserAsync(CreateUserRequestDto request)
        {
            // ponytail: check-then-insert, like share grants; a simultaneous duplicate hits the unique index (500).
            if (await _userRepository.UsernameExistsAsync(request.Username))
                throw new ConflictException("Username is already taken.");

            if (await _userRepository.EmailExistsAsync(request.Email))
                throw new ConflictException("Email is already registered.");

            var user = new User
            {
                Username = request.Username,
                Email = request.Email,
                PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.Password),
                CreatedAt = DateTime.UtcNow
            };

            await _userRepository.AddAsync(user);
            return user;
        }


        public async Task<User?> AuthenticateUserAsync(string username, string password)
        {
            var user = await _userRepository.GetByUsernameAsync(username);
            if (user == null || !BCrypt.Net.BCrypt.Verify(password, user.PasswordHash))
                return null;

            return user;
        }

        public async Task<UserResponseDto> UpdateUserAsync(Guid id, UpdateUserRequestDto request, Guid actorUserId)
        {
            var user = await GetOwnAccountAsync(id, actorUserId);

            if (!string.IsNullOrEmpty(request.Username) && request.Username != user.Username)
            {
                if (await _userRepository.UsernameExistsAsync(request.Username))
                    throw new ConflictException("Username is already taken.");
                user.Username = request.Username;
            }

            if (!string.IsNullOrEmpty(request.Email) && request.Email != user.Email)
            {
                if (await _userRepository.EmailExistsAsync(request.Email))
                    throw new ConflictException("Email is already registered.");
                user.Email = request.Email;
            }

            if (!string.IsNullOrEmpty(request.Password))
            {
                if (request.CurrentPassword == null || !BCrypt.Net.BCrypt.Verify(request.CurrentPassword, user.PasswordHash))
                    throw new ArgumentException("Current password is missing or incorrect.");
                user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.Password);
            }

            await _userRepository.UpdateAsync(user);
            return new UserResponseDto
            {
                Id = user.Id,
                Username = user.Username,
                Email = user.Email,
                CreatedAt = user.CreatedAt
            };
        }

        public async Task DeleteUserAsync(Guid id, Guid actorUserId)
        {
            var user = await GetOwnAccountAsync(id, actorUserId);
            await _userRepository.DeleteAsync(user);
        }

        // Users can only change or delete their own account.
        private async Task<User> GetOwnAccountAsync(Guid id, Guid actorUserId)
        {
            if (id != actorUserId)
                throw new UnauthorizedAccessException("You can only change your own account.");
            return await _userRepository.GetByIdAsync(id)
                ?? throw new KeyNotFoundException("User not found.");
        }
    }
}