using Microsoft.AspNetCore.Mvc;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using trial.Models;
using trial.Services;
using trial.Contracts.Users;
using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;
using trial.Utils;

namespace trial.Controllers
{
    [ApiController]
    [Authorize]
    [Route("api/[controller]")]
    public class UserController : ControllerBase
    {
        private readonly IUserService _userService;
        private readonly TokenService _tokenService;

        public UserController(IUserService userService, TokenService tokenService)
        {
            _userService = userService;
            _tokenService = tokenService;
        }

        [HttpGet]
        public async Task<ActionResult<IReadOnlyCollection<UserSummaryDto>>> GetAll()
        {
            var users = await _userService.GetAllUsersAsync();
            return Ok(users);
        }

        [HttpGet("{id}")]
        public async Task<ActionResult<UserResponseDto>> GetById(Guid id)
        {
            var user = await _userService.GetUserByIdAsync(id, User.GetUserId());
            if (user == null) return NotFound();
            return Ok(user);
        }

        // PATCH: only the fields sent are changed. Returns a fresh access token in X-Access-Token,
        // since the username claim may have changed. A password change also signs out every other
        // device and gives this browser a new refresh cookie.
        [HttpPatch("{id}")]
        public async Task<ActionResult<UserResponseDto>> Update(Guid id, [FromBody] UpdateUserRequestDto request)
        {
            var actorUserId = User.GetUserId();
            var updatedUser = await _userService.UpdateUserAsync(id, request, actorUserId);

            if (!string.IsNullOrEmpty(request.Password))
            {
                await _tokenService.RevokeAllRefreshTokensAsync(actorUserId);
                await _tokenService.StartSessionAsync(Response, actorUserId);
            }
            Response.Headers[TokenService.AccessTokenHeader] =
                await _tokenService.IssueAccessTokenAsync(actorUserId, updatedUser.Username);

            return Ok(updatedUser);
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(Guid id)
        {
            await _userService.DeleteUserAsync(id, User.GetUserId());
            TokenService.ClearRefreshCookie(Response); // the DB rows went with the user
            return NoContent();
        }
    }
}