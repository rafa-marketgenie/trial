using trial.Contracts.Permissions;
using trial.Models;
using trial.Repositories;

namespace trial.Services
{
    // Only a note's owner may grant, change or revoke shares on it.
    // A share may be read by the note's owner or by the user it was granted to.
    public class PermissionPolicyService : IPermissionPolicyService
    {
        private readonly IPermissionPolicyRepository _permissionPolicyRepository;
        private readonly INoteRepository _noteRepository;

        public PermissionPolicyService(IPermissionPolicyRepository permissionPolicyRepository, INoteRepository noteRepository)
        {
            _permissionPolicyRepository = permissionPolicyRepository;
            _noteRepository = noteRepository;
        }

        public async Task<PermissionPolicyResponseDto> GetPermissionPolicyAsync(int id, Guid actorUserId)
        {
            var policy = await GetPolicyAsync(id);
            if (policy.UserId != actorUserId && !await IsNoteOwnerAsync(policy.NoteId, actorUserId))
            {
                throw new KeyNotFoundException("Permission policy not found.");
            }

            return ToDto(policy);
        }

        public async Task<PermissionPolicyResponseDto> GrantPermissionAsync(GrantPermissionRequestDto request, Guid actorUserId)
        {
            await EnsureNoteOwnerAsync(request.NoteId, actorUserId);

            var newPolicy = new PermissionPolicy
            {
                UserId = request.UserId,
                NoteId = request.NoteId,
                PermissionType = request.PermissionType
            };

            await _permissionPolicyRepository.AddAsync(newPolicy);
            return ToDto(newPolicy);
        }

        public async Task UpdatePermissionPolicyAsync(int id, UpdatePermissionRequestDto request, Guid actorUserId)
        {
            var policy = await GetPolicyAsync(id);
            await EnsureNoteOwnerAsync(policy.NoteId, actorUserId);

            policy.PermissionType = request.PermissionType;
            await _permissionPolicyRepository.UpdateAsync(policy);
        }

        public async Task DeletePermissionPolicyAsync(int id, Guid actorUserId)
        {
            var policy = await GetPolicyAsync(id);
            await EnsureNoteOwnerAsync(policy.NoteId, actorUserId);

            await _permissionPolicyRepository.DeleteAsync(policy);
        }

        private async Task<PermissionPolicy> GetPolicyAsync(int id) =>
            await _permissionPolicyRepository.GetByIdAsync(id)
                ?? throw new KeyNotFoundException("Permission policy not found.");

        private async Task<bool> IsNoteOwnerAsync(Guid noteId, Guid actorUserId)
        {
            var note = await _noteRepository.GetByIdAsync(noteId);
            return note != null && note.CreatedByUserId == actorUserId;
        }

        // 404 if the note doesn't exist, 403 if it exists but belongs to someone else.
        // Note IDs are random GUIDs, so answering 403 rather than 404 reveals nothing useful.
        private async Task EnsureNoteOwnerAsync(Guid noteId, Guid actorUserId)
        {
            var note = await _noteRepository.GetByIdAsync(noteId)
                ?? throw new KeyNotFoundException("Note not found.");
            if (note.CreatedByUserId != actorUserId)
            {
                throw new UnauthorizedAccessException("Only the note's owner can manage its sharing.");
            }
        }

        private static PermissionPolicyResponseDto ToDto(PermissionPolicy p) => new()
        {
            Id = p.Id,
            UserId = p.UserId,
            NoteId = p.NoteId,
            PermissionType = p.PermissionType
        };
    }
}
