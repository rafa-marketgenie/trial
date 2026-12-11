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

        public async Task<IReadOnlyCollection<NoteResponseDto>> GetAllNotesAsync(Guid actorUserId)
        {
            var notes = await _noteRepository.GetAccessibleByUserIdAsync(actorUserId);
            return notes.Select(ToDto).ToList();
        }

        public async Task<NoteResponseDto> GetNoteByIdAsync(Guid id, Guid actorUserId)
        {
            return ToDto(await GetNoteWithAccessAsync(id, actorUserId, NoteAccess.View));
        }

        public async Task<IReadOnlyCollection<NoteResponseDto>> SearchNotesAsync(string? phrase, Guid actorUserId)
        {
            if (string.IsNullOrWhiteSpace(phrase))
            {
                return new List<NoteResponseDto>();
            }

            var notes = await _noteRepository.SearchNotesByPhraseAsync(phrase, actorUserId);
            return notes.Select(ToDto).ToList();
        }

        public async Task<NoteResponseDto> CreateNoteAsync(CreateNoteRequestDto request, Guid actorUserId)
        {
            if (request.GroupId.HasValue)
            {
                var group = await _noteGroupRepository.GetByIdAsync(request.GroupId.Value);
                if (group == null || !group.IsVisibleTo(actorUserId))
                    throw new ArgumentException($"Note group with ID {request.GroupId} does not exist.");
            }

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
            return ToDto(note);
        }

        public async Task UpdateNoteAsync(Guid id, UpdateNoteRequestDto request, Guid actorUserId)
        {
            var note = await GetNoteWithAccessAsync(id, actorUserId, NoteAccess.Edit);

            note.Title = request.Title ?? note.Title;
            note.Content = request.Content ?? note.Content;
            note.UpdatedAt = DateTime.UtcNow;

            await _noteRepository.UpdateAsync(note);
        }

        public async Task DeleteNoteAsync(Guid id, Guid actorUserId)
        {
            var note = await GetNoteWithAccessAsync(id, actorUserId, NoteAccess.Owner);
            await _noteRepository.DeleteAsync(note);
        }

        public async Task<IReadOnlyCollection<NoteResponseDto>> GetNotesByCreatedByUserIdAsync(Guid userId, Guid actorUserId)
        {
            if (userId != actorUserId)
            {
                return new List<NoteResponseDto>();
            }

            var notes = await _noteRepository.GetNotesByCreatedByUserIdAsync(userId);
            return notes.Select(ToDto).ToList();
        }

        // Loads the note and checks the actor has at least `required` access. Reads the DB, not the JWT,
        // so a share revoked a second ago is already refused for writes.
        private async Task<Note> GetNoteWithAccessAsync(Guid noteId, Guid actorUserId, NoteAccess required)
        {
            var note = await _noteRepository.GetByIdAsync(noteId)
                ?? throw new KeyNotFoundException("Note not found.");

            var access = NoteAccess.Owner;
            if (note.CreatedByUserId != actorUserId)
            {
                var policy = (await _permissionPolicyRepository.FindAsync(p => p.NoteId == noteId && p.UserId == actorUserId)).FirstOrDefault();
                access = policy == null ? NoteAccess.None
                       : policy.PermissionType == PermissionType.Edit ? NoteAccess.Edit
                       : NoteAccess.View;
            }

            if (access == NoteAccess.None) throw new KeyNotFoundException("Note not found.");
            if (access < required) throw new UnauthorizedAccessException($"This action requires {required} access to the note.");
            return note;
        }

        private static NoteResponseDto ToDto(Note n) => new()
        {
            Id = n.Id,
            Title = n.Title,
            Content = n.Content,
            CreatedAt = n.CreatedAt,
            UpdatedAt = n.UpdatedAt,
            GroupId = n.GroupId,
            CreatedByUserId = n.CreatedByUserId
        };
    }
}
