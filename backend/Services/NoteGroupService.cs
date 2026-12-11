using trial.Contracts.NoteGroups;
using trial.Models;
using trial.Repositories;

namespace trial.Services
{
    // Users see their own groups plus the global defaults (OwnerId == null).
    // Only the owner can change or delete a group; global groups are read-only for everyone.
    public class NoteGroupService : INoteGroupService
    {
        private readonly INoteGroupRepository _noteGroupRepository;

        public NoteGroupService(INoteGroupRepository noteGroupRepository)
        {
            _noteGroupRepository = noteGroupRepository;
        }

        public async Task<IReadOnlyCollection<NoteGroupResponseDto>> GetAllNoteGroupsAsync(Guid actorUserId)
        {
            var noteGroups = await _noteGroupRepository.FindAsync(g => g.OwnerId == null || g.OwnerId == actorUserId);
            return noteGroups.Select(ToDto).ToList();
        }

        public async Task<NoteGroupResponseDto> GetNoteGroupByIdAsync(int id, Guid actorUserId)
        {
            return ToDto(await GetVisibleGroupAsync(id, actorUserId));
        }

        public async Task<NoteGroupResponseDto> CreateNoteGroupAsync(CreateNoteGroupRequestDto request, Guid actorUserId)
        {
            var newNoteGroup = new NoteGroup
            {
                Name = request.Name,
                Color = request.Color,
                OwnerId = actorUserId
            };

            await _noteGroupRepository.AddAsync(newNoteGroup);
            return ToDto(newNoteGroup);
        }

        // PUT = full replacement (Name is required by the DTO).
        public async Task UpdateNoteGroupAsync(int id, UpdateNoteGroupRequestDto request, Guid actorUserId)
        {
            var noteGroup = await GetOwnGroupAsync(id, actorUserId);

            noteGroup.Name = request.Name;
            noteGroup.Color = request.Color;

            await _noteGroupRepository.UpdateAsync(noteGroup);
        }

        public async Task DeleteNoteGroupAsync(int id, Guid actorUserId)
        {
            var noteGroup = await GetOwnGroupAsync(id, actorUserId);
            await _noteGroupRepository.DeleteAsync(noteGroup);
        }

        // Another user's group answers 404, same as a note you can't see.
        private async Task<NoteGroup> GetVisibleGroupAsync(int id, Guid actorUserId)
        {
            var noteGroup = await _noteGroupRepository.GetByIdAsync(id);
            if (noteGroup == null || !noteGroup.IsVisibleTo(actorUserId))
                throw new KeyNotFoundException("Note group not found.");
            return noteGroup;
        }

        private async Task<NoteGroup> GetOwnGroupAsync(int id, Guid actorUserId)
        {
            var noteGroup = await GetVisibleGroupAsync(id, actorUserId);
            if (noteGroup.OwnerId == null)
                throw new UnauthorizedAccessException("Global groups are read-only.");
            return noteGroup;
        }

        private static NoteGroupResponseDto ToDto(NoteGroup g) => new()
        {
            Id = g.Id,
            Name = g.Name,
            Color = g.Color,
            IsGlobal = g.OwnerId == null
        };
    }
}
