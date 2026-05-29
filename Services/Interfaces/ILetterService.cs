using WebApplication1.DTOs.Letter;

namespace WebApplication1.Services.Interfaces;

public interface ILetterService
{
    Task<LetterResponseDto> CreateAsync(Guid userId, CreateLetterDto dto);
    Task<LetterResponseDto> UpdateAsync(Guid userId, Guid letterId, UpdateLetterDto dto);
    Task<PagedLetterResponseDto> GetPagedAsync(Guid userId, int pageSize, DateTime? cursor);
    Task<List<LetterListItemDto>> GetByStatusAsync(Guid userId, string status);
    Task<LetterResponseDto> GetByIdAsync(Guid userId, Guid letterId);
}
