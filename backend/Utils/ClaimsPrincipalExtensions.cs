using System.Security.Claims;
using trial.Models;
using trial.Services;

namespace trial.Utils
{
    public static class ClaimsPrincipalExtensions
    {
        public static Guid GetUserId(this ClaimsPrincipal user)
        {
            var idClaim = user.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (Guid.TryParse(idClaim, out Guid id))
            {
                return id;
            }
            // Every token we issue carries this claim, so reaching here is a server bug, not a client error.
            // (UnauthorizedAccessException is reserved for 403 responses, see Program.cs.)
            throw new InvalidOperationException("User ID claim is missing or invalid.");
        }

        // Access level as recorded in the JWT when it was issued. May be up to one token lifetime stale,
        // so use it only to authorize reads; writes re-check the database.
        public static NoteAccess GetNoteAccess(this ClaimsPrincipal user, Guid noteId)
        {
            var prefix = noteId + ":";
            var value = user.FindAll(TokenService.NoteAccessClaim)
                .Select(c => c.Value)
                .FirstOrDefault(v => v.StartsWith(prefix, StringComparison.OrdinalIgnoreCase));
            return value != null && Enum.TryParse(value[prefix.Length..], out NoteAccess access) ? access : NoteAccess.None;
        }
    }
}