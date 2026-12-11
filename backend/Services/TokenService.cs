using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;

using trial.Data;
using trial.Models;
using trial.Repositories;

namespace trial.Services
{
    // Issues both tokens:
    //  - access token (JWT, short-lived): user ID, username and one "note_access" claim per note the
    //    user can reach, valued "<noteId>:<View|Edit|Owner>". Read-only endpoints may trust it; anything
    //    that changes data re-checks the database (see NoteService.GetNoteWithAccessAsync).
    //  - refresh token (random, long-lived, httpOnly cookie): swapped for a new pair at /api/Auth/refresh,
    //    which is also how claims catch up with shares granted or revoked by other users.
    // Uses AppDbContext directly for refresh tokens: they only ever live here, so a repository
    // interface + class would be pure ceremony.
    public class TokenService
    {
        public const string NoteAccessClaim = "note_access";

        // Response header carrying a fresh access token after the caller's own note set changed.
        public const string AccessTokenHeader = "X-Access-Token";

        public const string RefreshCookie = "refresh_token";

        private readonly IConfiguration _config;
        private readonly INoteRepository _noteRepository;
        private readonly AppDbContext _context;
        private readonly SymmetricSecurityKey _signingKey;
        private readonly int _accessTokenExpiryMinutes;
        private readonly int _refreshTokenExpiryDays;

        public TokenService(IConfiguration config, INoteRepository noteRepository, AppDbContext context)
        {
            _config = config;
            _noteRepository = noteRepository;
            _context = context;
            _signingKey = CreateSigningKey(config);
            _accessTokenExpiryMinutes = config.GetValue("ApiSettings:AccessTokenExpiryMinutes", 15);
            _refreshTokenExpiryDays = config.GetValue("ApiSettings:RefreshTokenExpiryDays", 7);
        }

        public TimeSpan RefreshTokenLifetime => TimeSpan.FromDays(_refreshTokenExpiryDays);

        // Shared with Program.cs so signing and validation can't drift apart.
        public static SymmetricSecurityKey CreateSigningKey(IConfiguration config)
        {
            var secret = config["ApiSettings:Secret"];
            if (string.IsNullOrEmpty(secret) || Encoding.UTF8.GetByteCount(secret) < 32)
            {
                throw new InvalidOperationException(
                    "ApiSettings:Secret is missing or shorter than 32 bytes. Set it with user-secrets, " +
                    "an environment variable (ApiSettings__Secret) or appsettings.Development.json for local dev.");
            }
            return new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secret));
        }

        public async Task<string> IssueAccessTokenAsync(Guid userId, string username)
        {
            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, userId.ToString()),
                new Claim(ClaimTypes.Name, username)
            };

            // ponytail: one claim per note, the token grows ~60 bytes per note. Fine for hundreds of notes;
            // past ~400 the Authorization header nears common 32 KB limits. Upgrade path: drop the claims
            // and check reads in the DB like writes already do.
            foreach (var (noteId, access) in await _noteRepository.GetAccessMapAsync(userId))
            {
                claims.Add(new Claim(NoteAccessClaim, $"{noteId}:{access}"));
            }

            var token = new JwtSecurityToken(
                issuer: _config["ApiSettings:Issuer"],
                audience: _config["ApiSettings:Audience"],
                claims: claims,
                expires: DateTime.UtcNow.AddMinutes(_accessTokenExpiryMinutes),
                signingCredentials: new SigningCredentials(_signingKey, SecurityAlgorithms.HmacSha256)
            );

            return new JwtSecurityTokenHandler().WriteToken(token);
        }

        // Returns the raw token for the cookie; only its hash is stored.
        private async Task<string> CreateRefreshTokenAsync(Guid userId)
        {
            // Housekeeping: drop this user's expired tokens while we're here.
            await _context.RefreshTokens.Where(t => t.UserId == userId && t.ExpiresAt <= DateTime.UtcNow).ExecuteDeleteAsync();

            var raw = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
            _context.RefreshTokens.Add(new RefreshToken
            {
                UserId = userId,
                TokenHash = Hash(raw),
                ExpiresAt = DateTime.UtcNow.Add(RefreshTokenLifetime)
            });
            await _context.SaveChangesAsync();
            return raw;
        }

        // Single use: the presented token is deleted (the caller then starts a new session = rotation).
        // Returns the token's user, or null if the token is unknown or expired.
        // ponytail: no reuse detection. A stolen token used before its owner gets one refresh; the owner's
        // next refresh then fails and they log in again. Add token families if that matters.
        public async Task<User?> ConsumeRefreshTokenAsync(string raw)
        {
            var hash = Hash(raw);
            var stored = await _context.RefreshTokens.Include(t => t.User).FirstOrDefaultAsync(t => t.TokenHash == hash);
            if (stored == null) return null;

            _context.RefreshTokens.Remove(stored);
            await _context.SaveChangesAsync();

            return stored.ExpiresAt > DateTime.UtcNow ? stored.User : null;
        }

        public async Task RevokeRefreshTokenAsync(string raw)
        {
            var hash = Hash(raw);
            await _context.RefreshTokens.Where(t => t.TokenHash == hash).ExecuteDeleteAsync();
        }

        // Signs the user out on every device (used after a password change).
        public async Task RevokeAllRefreshTokensAsync(Guid userId)
        {
            await _context.RefreshTokens.Where(t => t.UserId == userId).ExecuteDeleteAsync();
        }

        public async Task StartSessionAsync(HttpResponse response, Guid userId)
        {
            var options = RefreshCookieOptions();
            options.MaxAge = RefreshTokenLifetime;
            response.Cookies.Append(RefreshCookie, await CreateRefreshTokenAsync(userId), options);
        }

        public static void ClearRefreshCookie(HttpResponse response) =>
            response.Cookies.Delete(RefreshCookie, RefreshCookieOptions());

        // httpOnly: page scripts (and any XSS) can't read it. SameSite=Strict: never sent on cross-site
        // requests, which rules out CSRF on /refresh. Path: only sent to the auth endpoints.
        // Secure works on http://localhost too: browsers treat localhost as a secure context.
        private static CookieOptions RefreshCookieOptions() => new()
        {
            HttpOnly = true,
            Secure = true,
            SameSite = SameSiteMode.Strict,
            Path = "/api/Auth"
        };

        private static string Hash(string raw) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(raw)));
    }
}
