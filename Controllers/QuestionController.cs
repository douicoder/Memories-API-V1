namespace WebApplication1.Controllers;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using WebApplication1.DTOs.Question;
using WebApplication1.Services.Interfaces;

[ApiController]
[Route("api/questions")]
[Authorize]
public class QuestionController : ControllerBase
{
    private readonly IQuestionService _questionService;

    public QuestionController(IQuestionService questionService)
    {
        _questionService = questionService;
    }

    [HttpGet("by-memory/{memoryId}")]
    public async Task<ActionResult<List<QuestionListItemDto>>> GetByMemory(Guid memoryId)
    {
        var userId = User.FindFirst("UserId")?.Value;

        if (!Guid.TryParse(userId, out var userIdGuid))
            return Unauthorized();

        var questions = await _questionService.GetByMemoryAsync(userIdGuid, memoryId);
        return Ok(questions);
    }

    [HttpGet("{questionId}")]
    public async Task<ActionResult<QuestionResponseDto>> GetById(Guid questionId)
    {
        var userId = User.FindFirst("UserId")?.Value;

        if (!Guid.TryParse(userId, out var userIdGuid))
            return Unauthorized();

        var question = await _questionService.GetByIdAsync(userIdGuid, questionId);
        return Ok(question);
    }

    [HttpPut("{questionId}/answer")]
    public async Task<ActionResult<QuestionResponseDto>> UpsertAnswer(Guid questionId, [FromBody] UpsertAnswerDto dto)
    {
        var userId = User.FindFirst("UserId")?.Value;

        if (!Guid.TryParse(userId, out var userIdGuid))
            return Unauthorized();

        var question = await _questionService.UpsertAnswerAsync(userIdGuid, questionId, dto);
        return Ok(question);
    }
}
