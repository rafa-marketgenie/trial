using Microsoft.AspNetCore.Mvc;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using trial.Models;
using trial.Services;
using trial.Contracts.Notes;
using Microsoft.AspNetCore.Authorization;
using trial.Utils;

namespace trial.Controllers
{
    [ApiController]
    [Authorize]
    [Route("api/[controller]")]
    public class NotesController : ControllerBase
    {
        private readonly INoteService _noteService;
        private readonly TokenService _tokenService;

        public NotesController(INoteService noteService, TokenService tokenService)
        {
            _noteService = noteService;
            _tokenService = tokenService;
        }

        [HttpGet]
        public async Task<ActionResult<IReadOnlyCollection<NoteResponseDto>>> GetAll()
        {
            var notes = await _noteService.GetAllNotesAsync(User.GetUserId());
            return Ok(notes);
        }

        [HttpGet("{id}")]
        public async Task<ActionResult<NoteResponseDto>> GetById(Guid id)
        {
            // Read authorized from the JWT claim (no DB lookup for the check). Same 404 as the
            // write paths when there's no access, so note IDs aren't confirmed to other users.
            var access = User.GetNoteAccess(id);
            if (access == NoteAccess.None) return NotFound();

            var note = await _noteService.GetNoteByIdAsync(id, access);
            if (note == null) return NotFound();
            return Ok(note);
        }

        [HttpGet("search")]
        public async Task<ActionResult<IReadOnlyCollection<NoteResponseDto>>> Search([FromQuery] string query)
        {
            var notes = await _noteService.SearchNotesAsync(query, User.GetUserId());
            return Ok(notes);
        }

        [HttpPost]
        public async Task<ActionResult<NoteResponseDto>> Create([FromBody] CreateNoteRequestDto request)
        {
            var actorUserId = User.GetUserId();
            var note = await _noteService.CreateNoteAsync(request, actorUserId);
            await SendFreshTokenAsync();
            return CreatedAtAction(nameof(GetById), new { id = note.Id }, note);
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> Update(Guid id, [FromBody] UpdateNoteRequestDto request)
        {
            await _noteService.UpdateNoteAsync(id, request, User.GetUserId());
            return NoContent();
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(Guid id)
        {
            await _noteService.DeleteNoteAsync(id, User.GetUserId());
            await SendFreshTokenAsync();
            return NoContent();
        }

        // The caller's note set just changed, so their token's claims are stale: hand them a new one.
        // (Other users affected by a share change pick theirs up on their next /api/Auth/refresh.)
        private async Task SendFreshTokenAsync()
        {
            Response.Headers[TokenService.AccessTokenHeader] =
                await _tokenService.IssueAccessTokenAsync(User.GetUserId(), User.Identity!.Name!);
        }
    }
}
