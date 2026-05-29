namespace WebApplication1.Services.Interfaces;

using WebApplication1.DTOs.Question;

public interface IQuestionService
{
    Task<List<QuestionListItemDto>> GetByMemoryAsync(Guid userId, Guid memoryId);
    Task<QuestionResponseDto> GetByIdAsync(Guid userId, Guid questionId);
    Task<QuestionResponseDto> UpsertAnswerAsync(Guid userId, Guid questionId, UpsertAnswerDto dto);
}
