namespace WebApplication1.Services.Interfaces;

public interface IAIQuestionGenerator
{
    Task<List<string>> GenerateQuestionsAsync(string memoryContent);
}
