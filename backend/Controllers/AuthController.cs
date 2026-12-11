using Microsoft.AspNetCore.Mvc;
using trial.Services;
using trial.Contracts.Auth;
using trial.Contracts.Users;

namespace trial.Controllers
{
    // Access token goes in the response body (the frontend keeps it in localStorage, as before).
    // Refresh token goes in an httpOnly cookie, see TokenService.StartSessionAsync.
    [ApiController]
    [Route("api/[controller]")]
    public class AuthController : ControllerBase
    {
        private readonly TokenService _tokenService;
        private readonly IUserService _userService;

        public AuthController(TokenService tokenService, IUserService userService)
        {
            _tokenService = tokenService;
            _userService = userService;
        }

        [HttpPost("login")]
        public async Task<IActionResult> Login([FromBody] LoginRequestDto request)
        {
            var user = await _userService.AuthenticateUserAsync(request.Username, request.Password);

            if (user == null)
                return Unauthorized("Invalid credentials");

            return await SignInAsync(user.Id, user.Username);
        }

        // 409 if the username or email is taken (ConflictException).
        [HttpPost("register")]
        public async Task<IActionResult> Register([FromBody] CreateUserRequestDto request)
        {
            var user = await _userService.CreateUserAsync(request);
            return await SignInAsync(user.Id, user.Username);
        }

        // Swaps the refresh cookie for a new access token (with up-to-date note claims) and a new cookie.
        [HttpPost("refresh")]
        public async Task<IActionResult> Refresh()
        {
            var raw = Request.Cookies[TokenService.RefreshCookie];
            var user = raw == null ? null : await _tokenService.ConsumeRefreshTokenAsync(raw);
            if (user == null)
            {
                TokenService.ClearRefreshCookie(Response);
                return Unauthorized();
            }

            return await SignInAsync(user.Id, user.Username);
        }

        // Ends this browser's session. The access token stays valid until it expires (at most 15 min).
        [HttpPost("logout")]
        public async Task<IActionResult> Logout()
        {
            var raw = Request.Cookies[TokenService.RefreshCookie];
            if (raw != null) await _tokenService.RevokeRefreshTokenAsync(raw);
            TokenService.ClearRefreshCookie(Response);
            return NoContent();
        }

        private async Task<IActionResult> SignInAsync(Guid userId, string username)
        {
            await _tokenService.StartSessionAsync(Response, userId);
            return Ok(new { token = await _tokenService.IssueAccessTokenAsync(userId, username) });
        }
    }
}
