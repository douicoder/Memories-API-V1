namespace WebApplication1.Services.Interfaces;

public interface IQuestionGenerationQueue
{
    Task EnqueueAsync(Guid memoryId);
    Task<Guid> DequeueAsync(CancellationToken cancellationToken);
}
