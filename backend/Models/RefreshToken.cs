using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace trial.Models
{
    // One row per signed-in browser, so signing in on a second device doesn't sign out the first.
    // Only a SHA-256 hash is stored: a leaked database doesn't hand out working tokens.
    public class RefreshToken
    {
        [Key]
        public int Id { get; set; }

        [ForeignKey(nameof(User))]
        public Guid UserId { get; set; }

        public User? User { get; set; }

        [Required]
        [StringLength(64)]
        public string TokenHash { get; set; } = string.Empty;

        public DateTime ExpiresAt { get; set; }
    }
}
