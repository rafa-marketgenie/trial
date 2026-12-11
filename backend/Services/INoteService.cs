using trial.Contracts.Notes;
using trial.Models;

namespace trial.Services
{
    public interface INoteService
    {
        Task<IReadOnlyCollection<NoteResponseDto>> GetAllNotesAsync(Guid actorUserId);

        Task<NoteResponseDto?> GetNoteByIdAsync(Guid id, NoteAccess access);

        Task<IReadOnlyCollection<NoteResponseDto>> SearchNotesAsync(string? phrase, Guid actorUserId);

        Task<NoteResponseDto> CreateNoteAsync(CreateNoteRequestDto request, Guid actorUserId);

        Task UpdateNoteAsync(Guid id, UpdateNoteRequestDto request, Guid actorUserId);

        Task DeleteNoteAsync(Guid id, Guid actorUserId);
    }
}
