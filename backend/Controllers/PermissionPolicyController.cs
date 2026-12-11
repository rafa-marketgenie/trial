using Microsoft.AspNetCore.Mvc;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using trial.utils;
using trial.Models;
using trial.Services;
using trial.Contracts.Permissions;
using Microsoft.AspNetCore.Authorization;
using trial.Utils;

namespace trial.Controllers
{
    [ApiController]
    [Authorize]
    [Route("api/[controller]")]
    public class PermissionPolicyController : ControllerBase
    {
        private readonly IPermissionPolicyService _permissionPolicyService;

        public PermissionPolicyController(IPermissionPolicyService permissionPolicyService)
        {
            _permissionPolicyService = permissionPolicyService;
        }

        [HttpGet("{id}")]
        public async Task<ActionResult<PermissionPolicyResponseDto>> GetById(int id)
        {
            return Ok(await _permissionPolicyService.GetPermissionPolicyAsync(id, User.GetUserId()));
        }

        [HttpGet("note/{noteId}")]
        public async Task<ActionResult<IReadOnlyCollection<PermissionPolicyResponseDto>>> GetForNote(Guid noteId)
        {
            return Ok(await _permissionPolicyService.GetSharesForNoteAsync(noteId, User.GetUserId()));
        }

        [HttpPost]
        public async Task<ActionResult<PermissionPolicyResponseDto>> Create([FromBody] GrantPermissionRequestDto request)
        {
            var policy = await _permissionPolicyService.GrantPermissionAsync(request, User.GetUserId());
            return CreatedAtAction(nameof(GetById), new { id = policy.Id }, policy);
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> Update(int id, [FromBody] UpdatePermissionRequestDto request)
        {
            await _permissionPolicyService.UpdatePermissionPolicyAsync(id, request, User.GetUserId());
            return NoContent();
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(int id)
        {
            await _permissionPolicyService.DeletePermissionPolicyAsync(id, User.GetUserId());
            return NoContent();
        }
    }
}