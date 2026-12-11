using trial.Contracts.NoteGroups;

namespace trial.Services
{
    public interface INoteGroupService
    {
        Task<IReadOnlyCollection<NoteGroupResponseDto>> GetAllNoteGroupsAsync(Guid actorUserId);

        Task<NoteGroupResponseDto> GetNoteGroupByIdAsync(int id, Guid actorUserId);

        Task<NoteGroupResponseDto> CreateNoteGroupAsync(CreateNoteGroupRequestDto request, Guid actorUserId);

        Task UpdateNoteGroupAsync(int id, UpdateNoteGroupRequestDto request, Guid actorUserId);

        Task DeleteNoteGroupAsync(int id, Guid actorUserId);
    }
}
