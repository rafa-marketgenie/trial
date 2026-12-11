using trial.Contracts.Permissions;
using trial.Models;
using trial.Repositories;
using trial.Utils;

namespace trial.Services
{
    // Only a note's owner may grant, change or revoke shares on it.
    // A share may be read by the note's owner or by the user it was granted to.
    public class PermissionPolicyService : IPermissionPolicyService
    {
        private readonly IPermissionPolicyRepository _permissionPolicyRepository;
        private readonly INoteRepository _noteRepository;
        private readonly IUserRepository _userRepository;

        public PermissionPolicyService(IPermissionPolicyRepository permissionPolicyRepository, INoteRepository noteRepository, IUserRepository userRepository)
        {
            _permissionPolicyRepository = permissionPolicyRepository;
            _noteRepository = noteRepository;
            _userRepository = userRepository;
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

        // Owner only: everyone the note is shared with.
        public async Task<IReadOnlyCollection<PermissionPolicyResponseDto>> GetSharesForNoteAsync(Guid noteId, Guid actorUserId)
        {
            await EnsureNoteOwnerAsync(noteId, actorUserId);
            var policies = await _permissionPolicyRepository.GetByNoteIdAsync(noteId);
            return policies.Select(ToDto).ToList();
        }

        public async Task<PermissionPolicyResponseDto> GrantPermissionAsync(GrantPermissionRequestDto request, Guid actorUserId)
        {
            await EnsureNoteOwnerAsync(request.NoteId, actorUserId);

            if (request.UserId == actorUserId)
                throw new ArgumentException("You already own this note.");
            var recipient = await _userRepository.GetByIdAsync(request.UserId)
                ?? throw new KeyNotFoundException("User not found.");
            // ponytail: check-then-insert; two simultaneous identical grants can still hit the unique
            // index and return 500. Catch DbUpdateException here if that ever shows up in practice.
            if ((await _permissionPolicyRepository.FindAsync(p => p.NoteId == request.NoteId && p.UserId == request.UserId)).Any())
                throw new ConflictException("This note is already shared with that user. Update the existing share instead.");

            var newPolicy = new PermissionPolicy
            {
                UserId = request.UserId,
                User = recipient,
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
            Username = p.User?.Username ?? string.Empty,
            NoteId = p.NoteId,
            PermissionType = p.PermissionType
        };
    }
}
