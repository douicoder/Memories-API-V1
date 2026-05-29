using WebApplication1.DTOs.Memory;

namespace WebApplication1.Services.Interfaces;

public interface IMemoryService
{
    Task<MemoryResponseDto> CreateMemoryAsync(Guid userId, CreateMemoryDto dto);
    Task<MemoryResponseDto> UpdateMemoryAsync(Guid userId, Guid memoryId, UpdateMemoryDto dto);
    Task<PagedMemoryResponseDto> GetPagedAsync(Guid userId, int pageSize, DateTime? cursor);
    Task<MemoryResponseDto> GetByIdAsync(Guid userId, Guid memoryId);
    Task<MemoryListItemDto?> GetRandomAsync(Guid userId);
    Task<List<MemoryListItemDto>> GetByEmojiAsync(Guid userId, string emoji);
    Task<List<MemoryListItemDto>> GetByDateRangeAsync(Guid userId, DateTime startDate, DateTime endDate);
}
