using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace trial.Models
{
    public class NoteGroup
    {
        [Key]
        public int Id {get; set;}

        [Required]
        [StringLength(128, MinimumLength = 1)]
        public string Name {get; set;} = string.Empty;

        public string Color {get; set;} = string.Empty;

        // null = global default group: visible to everyone, editable by no one (seeded by migration).
        [ForeignKey(nameof(Owner))]
        public Guid? OwnerId {get; set;}

        public User? Owner {get; set;}

        public bool IsVisibleTo(Guid userId) => OwnerId == null || OwnerId == userId;

        public ICollection<Note> GroupNotes {get; set;} = new List<Note>();
    }
}