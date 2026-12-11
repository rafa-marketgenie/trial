using Microsoft.AspNetCore.Mvc;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using trial.utils;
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

        public NotesController(INoteService noteService)
        {
            _noteService = noteService;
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
            return Ok(await _noteService.GetNoteByIdAsync(id, User.GetUserId()));
        }

        [HttpGet("user/{userId}")]
        public async Task<ActionResult<IReadOnlyCollection<NoteResponseDto>>> GetByUserId(Guid userId)
        {
            var actorUserId = User.GetUserId();

            var notes = await _noteService.GetNotesByCreatedByUserIdAsync(userId, actorUserId);
            return Ok(notes);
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
            return NoContent();
        }
    }
}
