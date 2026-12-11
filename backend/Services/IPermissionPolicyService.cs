using trial.Contracts.Permissions;

namespace trial.Services
{
    public interface IPermissionPolicyService
    {
        Task<PermissionPolicyResponseDto> GetPermissionPolicyAsync(int id, Guid actorUserId);

        Task<IReadOnlyCollection<PermissionPolicyResponseDto>> GetSharesForNoteAsync(Guid noteId, Guid actorUserId);

        Task<PermissionPolicyResponseDto> GrantPermissionAsync(GrantPermissionRequestDto request, Guid actorUserId);

        Task UpdatePermissionPolicyAsync(int id, UpdatePermissionRequestDto request, Guid actorUserId);

        Task DeletePermissionPolicyAsync(int id, Guid actorUserId);
    }
}