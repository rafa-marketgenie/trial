namespace trial.Contracts.NoteGroups
{
    public class NoteGroupResponseDto
    {
        public int Id { get; set; }

        public string Name { get; set; } = string.Empty;

        public string Color { get; set; } = string.Empty;

        // Global default groups are read-only.
        public bool IsGlobal { get; set; }
    }
}
