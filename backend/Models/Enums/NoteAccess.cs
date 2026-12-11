namespace trial.Models
{
    // What the current user may do with a note. Ordered, so checks read as `access >= NoteAccess.Edit`.
    public enum NoteAccess
    {
        None,
        View,
        Edit,
        Owner
    }
}
