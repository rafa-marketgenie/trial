using System.ComponentModel.DataAnnotations;
using trial.Models;

namespace trial.Contracts.Permissions
{
    public class GrantPermissionRequestDto
    {
        public Guid UserId { get; set; }

        public Guid NoteId { get; set; }

        [Required]
        public PermissionType PermissionType { get; set; } = PermissionType.View;
    }
}
