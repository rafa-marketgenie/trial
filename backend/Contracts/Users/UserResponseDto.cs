namespace trial.Contracts.Users
{
    public class UserResponseDto
    {
        public Guid Id { get; set; }

        public string Username { get; set; } = string.Empty;

        // Only filled in when users look up their own account.
        public string? Email { get; set; }

        public DateTime CreatedAt { get; set; }
    }
}
