using trial.Models;

namespace trial.Repositories
{
    public interface INoteRepository : IRepository<Note, Guid>
    {
        public Task<IReadOnlyCollection<Note>> GetNotesByCreatedByUserIdAsync(Guid userId);

        public Task<IReadOnlyCollection<Note>> GetNotesByNoteGroupIdAsync(int noteGroupId);

        public Task<IReadOnlyCollection<Note>> SearchNotesByPhraseAsync(string phrase, Guid userId);
        public Task<IReadOnlyCollection<Note>> GetAccessibleByUserIdAsync(Guid userId);
    }
}