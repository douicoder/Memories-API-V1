using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WebApplication1.DTOs.Letter;
using WebApplication1.Services.Interfaces;

namespace WebApplication1.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class LettersController : ControllerBase
{
    private readonly ILetterService _letterService;

    public LettersController(ILetterService letterService)
    {
        _letterService = letterService;
    }

    private Guid GetUserId()
    {
        var userIdClaim = User.FindFirst("UserId")?.Value;
        if (!Guid.TryParse(userIdClaim, out var userId))
        {
            throw new UnauthorizedAccessException("Invalid user ID in token.");
        }
        return userId;
    }

    [HttpPost]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<LetterResponseDto>> CreateLetter([FromBody] CreateLetterDto dto)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        var userId = GetUserId();
        var result = await _letterService.CreateAsync(userId, dto);
        return Created(nameof(CreateLetter), result);
    }

    [HttpPut("{id}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<LetterResponseDto>> UpdateLetter(Guid id, [FromBody] UpdateLetterDto dto)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        var userId = GetUserId();
        var result = await _letterService.UpdateAsync(userId, id, dto);
        return Ok(result);
    }

    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<PagedLetterResponseDto>> GetPaged([FromQuery] int pageSize = 10, [FromQuery] DateTime? cursor = null)
    {
        var userId = GetUserId();
        var result = await _letterService.GetPagedAsync(userId, pageSize, cursor);
        return Ok(result);
    }

    [HttpGet("by-status/{status}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<List<LetterListItemDto>>> GetByStatus(string status)
    {
        if (string.IsNullOrWhiteSpace(status))
        {
            return BadRequest("Status cannot be empty.");
        }

        var userId = GetUserId();
        var result = await _letterService.GetByStatusAsync(userId, status);
        return Ok(result);
    }

    [HttpGet("{id}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<LetterResponseDto>> GetById(Guid id)
    {
        var userId = GetUserId();
        var result = await _letterService.GetByIdAsync(userId, id);
        return Ok(result);
    }
}
