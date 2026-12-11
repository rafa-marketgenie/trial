namespace trial.Utils
{
    // The request clashes with existing data (duplicate share, taken username...). Mapped to 409 in Program.cs.
    public class ConflictException : Exception
    {
        public ConflictException(string message) : base(message) { }
    }
}
