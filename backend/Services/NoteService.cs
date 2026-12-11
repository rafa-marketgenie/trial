using trial.Contracts.Notes;
using trial.Models;
using trial.Repositories;

namespace trial.Services
{
    // Authorization rules for notes live here, in one place:
    //   no access          -> KeyNotFoundException (404, so note IDs of other users aren't confirmed)
    //   access, too little -> UnauthorizedAccessException (403)
    // Program.cs maps both exceptions to status codes.
    public class NoteService : INoteService
    {
        private readonly INoteRepository _noteRepository;
        private readonly INoteGroupRepository _noteGroupRepository;
        private readonly IPermissionPolicyRepository _permissionPolicyRepository;

        public NoteService(INoteRepository noteRepository, INoteGroupRepository noteGroupRepository, IPermissionPolicyRepository permissionPolicyRepository)
        {
            _noteRepository = noteRepository;
            _noteGroupRepository = noteGroupRepository;
            _permissionPolicyRepository = permissionPolicyRepository;
        }

        // Your notes and the notes shared with you; each says your access level.
        public async Task<IReadOnlyCollection<NoteResponseDto>> GetAllNotesAsync(Guid actorUserId)
        {
            var notes = await _noteRepository.GetAccessibleByUserIdAsync(actorUserId);
            return notes.Select(n => ToDto(n, AccessOf(n, actorUserId))).ToList();
        }

        // `access` comes from the caller's JWT claim (see NotesController.GetById).
        public async Task<NoteResponseDto?> GetNoteByIdAsync(Guid id, NoteAccess access)
        {
            var note = await _noteRepository.GetByIdAsync(id);
            return note == null ? null : ToDto(note, access);
        }

        public async Task<IReadOnlyCollection<NoteResponseDto>> SearchNotesAsync(string? phrase, Guid actorUserId)
        {
            if (string.IsNullOrWhiteSpace(phrase))
            {
                return new List<NoteResponseDto>();
            }

            var notes = await _noteRepository.SearchNotesByPhraseAsync(phrase, actorUserId);
            return notes.Select(n => ToDto(n, AccessOf(n, actorUserId))).ToList();
        }

        public async Task<NoteResponseDto> CreateNoteAsync(CreateNoteRequestDto request, Guid actorUserId)
        {
            await EnsureGroupUsableAsync(request.GroupId, actorUserId);

            var note = new Note
            {
                Title = request.Title,
                Content = request.Content,
                GroupId = request.GroupId,
                CreatedByUserId = actorUserId,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };

            await _noteRepository.AddAsync(note);
            return ToDto(note, NoteAccess.Owner);
        }

        // PUT = full replacement: every field is written, GroupId null means "no group".
        // Groups are the owner's way of organizing, so only the owner may change a note's group;
        // an editor must send the current GroupId back unchanged.
        public async Task UpdateNoteAsync(Guid id, UpdateNoteRequestDto request, Guid actorUserId)
        {
            var (note, access) = await GetNoteWithAccessAsync(id, actorUserId, NoteAccess.Edit);

            if (request.GroupId != note.GroupId)
            {
                if (access != NoteAccess.Owner)
                    throw new UnauthorizedAccessException("Only the note's owner can change its group.");
                await EnsureGroupUsableAsync(request.GroupId, actorUserId);
            }

            note.Title = request.Title;
            note.Content = request.Content;
            note.GroupId = request.GroupId;
            note.UpdatedAt = DateTime.UtcNow;

            await _noteRepository.UpdateAsync(note);
        }

        public async Task DeleteNoteAsync(Guid id, Guid actorUserId)
        {
            var (note, _) = await GetNoteWithAccessAsync(id, actorUserId, NoteAccess.Owner);
            await _noteRepository.DeleteAsync(note);
        }

        // Loads the note and checks the actor has at least `required` access. Reads the DB, not the JWT,
        // so a share revoked a second ago is already refused for writes.
        private async Task<(Note Note, NoteAccess Access)> GetNoteWithAccessAsync(Guid noteId, Guid actorUserId, NoteAccess required)
        {
            var note = await _noteRepository.GetByIdAsync(noteId)
                ?? throw new KeyNotFoundException("Note not found.");

            var access = NoteAccess.Owner;
            if (note.CreatedByUserId != actorUserId)
            {
                var policy = (await _permissionPolicyRepository.FindAsync(p => p.NoteId == noteId && p.UserId == actorUserId)).FirstOrDefault();
                access = policy == null ? NoteAccess.None : AccessOf(policy.PermissionType);
            }

            if (access == NoteAccess.None) throw new KeyNotFoundException("Note not found.");
            if (access < required) throw new UnauthorizedAccessException($"This action requires {required} access to the note.");
            return (note, access);
        }

        private async Task EnsureGroupUsableAsync(int? groupId, Guid actorUserId)
        {
            if (groupId == null) return;
            var group = await _noteGroupRepository.GetByIdAsync(groupId.Value);
            if (group == null || !group.IsVisibleTo(actorUserId))
                throw new ArgumentException($"Note group with ID {groupId} does not exist.");
        }

        // For notes loaded through NoteRepository.AccessibleBy, whose PermissionPolicies are
        // pre-filtered to the user's own share.
        private static NoteAccess AccessOf(Note n, Guid userId) =>
            n.CreatedByUserId == userId ? NoteAccess.Owner
            : n.PermissionPolicies.FirstOrDefault() is { } policy ? AccessOf(policy.PermissionType)
            : NoteAccess.None;

        private static NoteAccess AccessOf(PermissionType type) =>
            type == PermissionType.Edit ? NoteAccess.Edit : NoteAccess.View;

        private static NoteResponseDto ToDto(Note n, NoteAccess access) => new()
        {
            Id = n.Id,
            Title = n.Title,
            Content = n.Content,
            CreatedAt = n.CreatedAt,
            UpdatedAt = n.UpdatedAt,
            GroupId = n.GroupId,
            CreatedByUserId = n.CreatedByUserId,
            Access = access
        };
    }
}
