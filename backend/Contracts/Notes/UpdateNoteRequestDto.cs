using System.ComponentModel.DataAnnotations;

namespace trial.Contracts.Notes
{
    // PUT = full replacement: send every field. GroupId null removes the note from its group.
    // Same rules as CreateNoteRequestDto: an empty title or content is allowed (a cleared note is valid).
    public class UpdateNoteRequestDto
    {
        [StringLength(128)]
        public string Title { get; set; } = string.Empty;

        [StringLength(25565)]
        public string Content { get; set; } = string.Empty;

        [Range(1, int.MaxValue)]
        public int? GroupId { get; set; }
    }
}
