using System.ComponentModel.DataAnnotations;

namespace trial.Contracts.Users
{
    // PATCH semantics: only the fields you send are changed.
    public class UpdateUserRequestDto
    {
        [StringLength(50, MinimumLength = 3)]
        public string? Username { get; set; }

        [EmailAddress]
        [StringLength(100)]
        public string? Email { get; set; }

        [StringLength(128, MinimumLength = 8)]
        public string? Password { get; set; }

        // Required when changing Password, so a stolen access token alone can't take over the account.
        [StringLength(128)]
        public string? CurrentPassword { get; set; }
    }
}
