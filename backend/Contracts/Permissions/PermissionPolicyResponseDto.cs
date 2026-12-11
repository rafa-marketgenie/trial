using trial.Models;

namespace trial.Contracts.Permissions
{
    public class PermissionPolicyResponseDto
    {
        public int Id { get; set; }


        public Guid UserId { get; set; }

        // The recipient's username, so the share list can be shown without another request.
        public string Username { get; set; } = string.Empty;

        public Guid NoteId { get; set; }

        public PermissionType PermissionType { get; set; }
    }
}
