using Microsoft.EntityFrameworkCore;
using WebApplication1.Data;
using WebApplication1.Domains;
using WebApplication1.Services.Interfaces;

namespace WebApplication1.Infrastructure.Background;

public class QuestionGenerationBackgroundService : BackgroundService
{
    private readonly IQuestionGenerationQueue _queue;
    private readonly IServiceScopeFactory _serviceScopeFactory;
    private readonly ILogger<QuestionGenerationBackgroundService> _logger;

    public QuestionGenerationBackgroundService(
        IQuestionGenerationQueue queue,
        IServiceScopeFactory serviceScopeFactory,
        ILogger<QuestionGenerationBackgroundService> logger)
    {
        _queue = queue;
        _serviceScopeFactory = serviceScopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Question generation background service started.");

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                var memoryId = await _queue.DequeueAsync(stoppingToken);

                using var scope = _serviceScopeFactory.CreateAsyncScope();
                var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                var aiGenerator = scope.ServiceProvider.GetRequiredService<IAIQuestionGenerator>();

                var memory = await context.Memories
                    .AsNoTracking()
                    .FirstOrDefaultAsync(m => m.Id == memoryId, stoppingToken);

                if (memory == null)
                {
                    _logger.LogWarning("Memory {MemoryId} not found for question generation.", memoryId);
                    continue;
                }

                var existingQuestionsCount = await context.Questions
                    .AsNoTracking()
                    .CountAsync(q => q.MemoryId == memoryId, stoppingToken);

                if (existingQuestionsCount > 0)
                {
                    _logger.LogInformation("Memory {MemoryId} already has questions, skipping generation.", memoryId);
                    continue;
                }

                _logger.LogInformation("Generating questions for memory {MemoryId}.", memoryId);

                var questions = await aiGenerator.GenerateQuestionsAsync(memory.Content);

                var questionEntities = questions.Select(q => new Question
                {
                    Id = Guid.NewGuid(),
                    MemoryId = memoryId,
                    Content = q,
                    Answer = null,
                    IsAnswered = false,
                    CreatedAt = DateTime.UtcNow
                }).ToList();

                await context.Questions.AddRangeAsync(questionEntities, stoppingToken);
                await context.SaveChangesAsync(stoppingToken);

                _logger.LogInformation("Generated {QuestionCount} questions for memory {MemoryId}.", questionEntities.Count, memoryId);
            }
            catch (OperationCanceledException)
            {
                _logger.LogInformation("Question generation service is shutting down.");
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error generating questions. Service will continue processing.");
            }
        }
    }
}
