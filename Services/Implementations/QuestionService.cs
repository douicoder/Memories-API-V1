namespace WebApplication1.Services.Implementations;

using AutoMapper;
using Microsoft.EntityFrameworkCore;
using WebApplication1.Data;
using WebApplication1.Domains;
using WebApplication1.DTOs.Question;
using WebApplication1.Services.Interfaces;

public class QuestionService : IQuestionService
{
    private readonly AppDbContext _context;
    private readonly IMapper _mapper;

    public QuestionService(AppDbContext context, IMapper mapper)
    {
        _context = context;
        _mapper = mapper;
    }

    public async Task<List<QuestionListItemDto>> GetByMemoryAsync(Guid userId, Guid memoryId)
    {
        var memory = await _context.Memories
            .AsNoTracking()
            .FirstOrDefaultAsync(m => m.Id == memoryId);

        if (memory == null)
            throw new KeyNotFoundException("Memory not found.");

        if (memory.UserId != userId)
            throw new UnauthorizedAccessException("You can only view your own memories.");

        var questions = await _context.Questions
            .AsNoTracking()
            .Where(q => q.MemoryId == memoryId)
            .OrderByDescending(q => q.CreatedAt)
            .ToListAsync();

        return questions.Select(q => _mapper.Map<QuestionListItemDto>(q)).ToList();
    }

    public async Task<QuestionResponseDto> GetByIdAsync(Guid userId, Guid questionId)
    {
        var question = await _context.Questions
            .AsNoTracking()
            .Include(q => q.Memory)
            .FirstOrDefaultAsync(q => q.Id == questionId);

        if (question == null)
            throw new KeyNotFoundException("Question not found.");

        if (question.Memory.UserId != userId)
            throw new UnauthorizedAccessException("You can only view your own questions.");

        return MapToResponseDto(question);
    }

    public async Task<QuestionResponseDto> UpsertAnswerAsync(Guid userId, Guid questionId, UpsertAnswerDto dto)
    {
        var question = await _context.Questions
            .Include(q => q.Memory)
            .FirstOrDefaultAsync(q => q.Id == questionId);

        if (question == null)
            throw new KeyNotFoundException("Question not found.");

        if (question.Memory.UserId != userId)
            throw new UnauthorizedAccessException("You can only answer your own questions.");

        var trimmedAnswer = dto.Answer.Trim();

        if (!question.IsAnswered)
        {
            question.Answer = trimmedAnswer;
            question.IsAnswered = true;
            question.AnsweredAt = DateTime.UtcNow;
        }
        else
        {
            question.Answer = trimmedAnswer;
            question.AnsweredAt = DateTime.UtcNow;
        }

        _context.Questions.Update(question);
        await _context.SaveChangesAsync();

        return MapToResponseDto(question);
    }

    private QuestionResponseDto MapToResponseDto(Question question) =>
        _mapper.Map<QuestionResponseDto>(question);
}
