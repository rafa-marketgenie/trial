using trial.Models;

namespace trial.Repositories
{
    public interface INoteRepository : IRepository<Note, Guid>
    {

        public Task<IReadOnlyCollection<Note>> SearchNotesByPhraseAsync(string phrase, Guid userId);
        public Task<IReadOnlyCollection<Note>> GetAccessibleByUserIdAsync(Guid userId);
        public Task<IReadOnlyDictionary<Guid, NoteAccess>> GetAccessMapAsync(Guid userId);
    }
}