using Microsoft.EntityFrameworkCore;
using trial.Data;
using trial.Models;

namespace trial.Repositories
{
    public class NoteRepository : INoteRepository
    {
        private readonly AppDbContext _context;

        public NoteRepository(AppDbContext context)
        {
            _context = context;
        }

        public async Task<Note?> GetByIdAsync(Guid id)
        {
            return await _context.Notes.FindAsync(id);
        }

        public async Task<IEnumerable<Note>> GetAllAsync()
        {
            return await _context.Notes.ToListAsync();
        }

        public async Task<IEnumerable<Note>> FindAsync(System.Linq.Expressions.Expression<Func<Note, bool>> predicate)
        {
            return await _context.Notes.Where(predicate).ToListAsync();
        }

        public async Task AddAsync(Note entity)
        {
            await _context.Notes.AddAsync(entity);
            await _context.SaveChangesAsync();
        }

        public async Task UpdateAsync(Note entity)
        {
            _context.Notes.Update(entity);
            await _context.SaveChangesAsync();
        }

        public async Task DeleteAsync(Note entity)
        {
            _context.Notes.Remove(entity);
            await _context.SaveChangesAsync();
        }

        public async Task<bool> ExistsAsync(Guid id)
        {
            return await _context.Notes.AnyAsync(u => u.Id == id);
        }

        public async Task<IReadOnlyCollection<Note>> GetAccessibleByUserIdAsync(Guid userId)
        {
            return await AccessibleBy(userId).ToListAsync();
        }

        public async Task<IReadOnlyCollection<Note>> SearchNotesByPhraseAsync(string phrase, Guid userId)
        {
            return await AccessibleBy(userId)
                .Where(n => n.Title.Contains(phrase) || n.Content.Contains(phrase))
                .ToListAsync();
        }

        // Every note the user can reach, with their access level. Feeds the JWT claims.
        public async Task<IReadOnlyDictionary<Guid, NoteAccess>> GetAccessMapAsync(Guid userId)
        {
            var rows = await AccessibleBy(userId)
                .Select(n => new
                {
                    n.Id,
                    IsOwner = n.CreatedByUserId == userId,
                    Shared = n.PermissionPolicies.Where(p => p.UserId == userId).Select(p => (PermissionType?)p.PermissionType).FirstOrDefault()
                })
                .ToListAsync();

            return rows.ToDictionary(
                r => r.Id,
                r => r.IsOwner ? NoteAccess.Owner : r.Shared == PermissionType.Edit ? NoteAccess.Edit : NoteAccess.View);
        }

        // Notes the user owns or has any share on. PermissionPolicies is loaded with only the user's own
        // share, so callers can read their access level from it (NoteService.AccessOf).
        private IQueryable<Note> AccessibleBy(Guid userId) =>
            _context.Notes
                .Include(n => n.PermissionPolicies.Where(p => p.UserId == userId))
                .Where(n => n.CreatedByUserId == userId || n.PermissionPolicies.Any(p => p.UserId == userId));
    }
}