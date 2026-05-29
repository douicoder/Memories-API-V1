namespace WebApplication1.Services.Implementations;

using System.Threading.Channels;
using WebApplication1.Services.Interfaces;

public class QuestionGenerationQueue : IQuestionGenerationQueue
{
    private readonly Channel<Guid> _channel;

    public QuestionGenerationQueue()
    {
        _channel = Channel.CreateUnbounded<Guid>();
    }

    public async Task EnqueueAsync(Guid memoryId)
    {
        await _channel.Writer.WriteAsync(memoryId);
    }

    public async Task<Guid> DequeueAsync(CancellationToken cancellationToken)
    {
        return await _channel.Reader.ReadAsync(cancellationToken);
    }
}
