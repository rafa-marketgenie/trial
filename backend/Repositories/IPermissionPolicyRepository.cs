using trial.Models;

namespace trial.Repositories
{
    public interface IPermissionPolicyRepository : IRepository<PermissionPolicy>
    {
        Task<IReadOnlyCollection<PermissionPolicy>> GetByNoteIdAsync(Guid noteId);
    }
}