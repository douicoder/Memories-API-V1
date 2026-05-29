using AutoMapper;
using Microsoft.EntityFrameworkCore;
using WebApplication1.Data;
using WebApplication1.Domains;
using WebApplication1.DTOs.Memory;
using WebApplication1.Services.Interfaces;

namespace WebApplication1.Services.Implementations;

public class MemoryService : IMemoryService
{
    private const int MaxImageSize = 5 * 1024 * 1024;
    private const int MaxImagesPerMemory = 3;
    private const int MinContentLengthForQuestions = 75;
    private static readonly List<string> AllowedContentTypes = new() { "image/jpeg", "image/png" };

    private readonly AppDbContext _context;
    private readonly IQuestionGenerationQueue _questionQueue;
    private readonly IEncryptionService _encryptionService;
    private readonly IMapper _mapper;

    public MemoryService(
        AppDbContext context, 
        IQuestionGenerationQueue questionQueue, 
        IEncryptionService encryptionService,
        IMapper mapper)
    {
        _context = context;
        _questionQueue = questionQueue;
        _encryptionService = encryptionService;
        _mapper = mapper;
    }

    public async Task<MemoryResponseDto> CreateMemoryAsync(Guid userId, CreateMemoryDto dto)
    {
        var existing = await _context.Memories
            .AsNoTracking()
            .FirstOrDefaultAsync(m => 
                m.ClientGeneratedId == dto.ClientGeneratedId && 
                m.UserId == userId);

        if (existing != null)
        {
            return await GetByIdAsync(userId, existing.Id);
        }

        ValidateImages(dto.Images);

        var memory = new Memory
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            ClientGeneratedId = dto.ClientGeneratedId,
            Title = _encryptionService.Encrypt(dto.Title.Trim()),
            Content = _encryptionService.Encrypt(dto.Content.Trim()),
            Emoji = dto.Emoji.Trim(),
            UserCreatedAt = dto.CreatedAt,
            ServerCreatedAt = DateTime.UtcNow
        };

        if (dto.Images != null && dto.Images.Count > 0)
        {
            foreach (var file in dto.Images)
            {
                var imageData = await ConvertFormFileToByteArray(file);
                memory.MediaFiles.Add(new Media
                {
                    Id = Guid.NewGuid(),
                    MemoryId = memory.Id,
                    ImageData = imageData
                });
            }
        }

        _context.Memories.Add(memory);
        await _context.SaveChangesAsync();

        if (dto.GenerateQuestions && dto.Content.Trim().Length > MinContentLengthForQuestions)
        {
            await _questionQueue.EnqueueAsync(memory.Id);
        }

        return MapToResponseDto(memory);
    }

    public async Task<MemoryResponseDto> UpdateMemoryAsync(Guid userId, Guid memoryId, UpdateMemoryDto dto)
    {
        var memory = await _context.Memories
            .Include(m => m.MediaFiles)
            .FirstOrDefaultAsync(m => m.Id == memoryId);

        if (memory == null)
        {
            throw new KeyNotFoundException("Memory not found.");
        }

        if (memory.UserId != userId)
        {
            throw new UnauthorizedAccessException("You can only update your own memories.");
        }

        if (!string.IsNullOrWhiteSpace(dto.Content))
        {
            memory.Content = _encryptionService.Encrypt(dto.Content.Trim());
        }

        if (!string.IsNullOrWhiteSpace(dto.Emoji))
        {
            memory.Emoji = dto.Emoji.Trim();
        }

        if (dto.Images != null && dto.Images.Count > 0)
        {
            ValidateImages(dto.Images);

            memory.MediaFiles.Clear();

            foreach (var file in dto.Images)
            {
                var imageData = await ConvertFormFileToByteArray(file);
                memory.MediaFiles.Add(new Media
                {
                    Id = Guid.NewGuid(),
                    MemoryId = memory.Id,
                    ImageData = imageData
                });
            }
        }

        memory.UpdatedAt = DateTime.UtcNow;

        _context.Memories.Update(memory);
        await _context.SaveChangesAsync();

        if (!string.IsNullOrWhiteSpace(dto.Content) && dto.Content.Trim().Length > MinContentLengthForQuestions)
        {
            var existingQuestionsCount = await _context.Questions
                .AsNoTracking()
                .CountAsync(q => q.MemoryId == memoryId);

            if (existingQuestionsCount == 0)
            {
                await _questionQueue.EnqueueAsync(memory.Id);
            }
        }

        return MapToResponseDto(memory);
    }

    public async Task<PagedMemoryResponseDto> GetPagedAsync(Guid userId, int pageSize, DateTime? cursor)
    {
        if (pageSize <= 0 || pageSize > 50)
        {
            pageSize = 10;
        }

        var query = _context.Memories
            .Where(m => m.UserId == userId);

        if (cursor.HasValue)
        {
            query = query.Where(m => m.ServerCreatedAt < cursor.Value);
        }

        var memories = await query
            .OrderByDescending(m => m.ServerCreatedAt)
            .Take(pageSize + 1)
            .Include(m => m.MediaFiles)
            .ToListAsync();

        var hasMore = memories.Count > pageSize;
        if (hasMore)
        {
            memories = memories.Take(pageSize).ToList();
        }

        var dtos = memories.Select(m => 
        {
            var dto = _mapper.Map<MemoryListItemDto>(m);
            dto.Title = _encryptionService.Decrypt(m.Title);
            dto.Content = _encryptionService.Decrypt(m.Content);
            dto.ImageCount = m.MediaFiles.Count;
            return dto;
        }).ToList();

        var nextCursor = memories.Count > 0 ? (DateTime?)memories.Last().ServerCreatedAt : null;

        return new PagedMemoryResponseDto
        {
            Items = dtos,
            NextCursor = nextCursor,
            HasMore = hasMore
        };
    }

    public async Task<MemoryResponseDto> GetByIdAsync(Guid userId, Guid memoryId)
    {
        var memory = await _context.Memories
            .Include(m => m.MediaFiles)
            .FirstOrDefaultAsync(m => m.Id == memoryId);

        if (memory == null)
        {
            throw new KeyNotFoundException("Memory not found.");
        }

        if (memory.UserId != userId)
        {
            throw new UnauthorizedAccessException("You can only view your own memories.");
        }

        return MapToResponseDto(memory);
    }

    public async Task<MemoryListItemDto?> GetRandomAsync(Guid userId)
    {
        var count = await _context.Memories
            .Where(m => m.UserId == userId)
            .CountAsync();

        if (count == 0)
        {
            return null;
        }

        var randomIndex = new Random().Next(count);

        var memory = await _context.Memories
            .Where(m => m.UserId == userId)
            .OrderBy(m => m.UserCreatedAt)
            .Skip(randomIndex)
            .Include(m => m.MediaFiles)
            .FirstOrDefaultAsync();

        if (memory == null)
            return null;

        var dto = _mapper.Map<MemoryListItemDto>(memory);
        dto.Title = _encryptionService.Decrypt(memory.Title);
        dto.Content = _encryptionService.Decrypt(memory.Content);
        dto.ImageCount = memory.MediaFiles.Count;
        return dto;
    }

    public async Task<List<MemoryListItemDto>> GetByEmojiAsync(Guid userId, string emoji)
    {
        if (string.IsNullOrWhiteSpace(emoji))
        {
            throw new InvalidOperationException("Emoji cannot be empty.");
        }

        var memories = await _context.Memories
            .Where(m => m.UserId == userId && m.Emoji == emoji.Trim())
            .OrderByDescending(m => m.ServerCreatedAt)
            .Include(m => m.MediaFiles)
            .ToListAsync();

        return memories.Select(m => 
        {
            var dto = _mapper.Map<MemoryListItemDto>(m);
            dto.Title = _encryptionService.Decrypt(m.Title);
            dto.Content = _encryptionService.Decrypt(m.Content);
            dto.ImageCount = m.MediaFiles.Count;
            return dto;
        }).ToList();
    }

    public async Task<List<MemoryListItemDto>> GetByDateRangeAsync(Guid userId, DateTime startDate, DateTime endDate)
    {
        if (startDate > endDate)
        {
            throw new InvalidOperationException("Start date cannot be after end date.");
        }

        var start = startDate.Date;
        var end = endDate.Date.AddDays(1);

        var memories = await _context.Memories
            .Where(m => m.UserId == userId && m.UserCreatedAt >= start && m.UserCreatedAt < end)
            .OrderByDescending(m => m.ServerCreatedAt)
            .Include(m => m.MediaFiles)
            .ToListAsync();

        return memories.Select(m => 
        {
            var dto = _mapper.Map<MemoryListItemDto>(m);
            dto.Title = _encryptionService.Decrypt(m.Title);
            dto.Content = _encryptionService.Decrypt(m.Content);
            dto.ImageCount = m.MediaFiles.Count;
            return dto;
        }).ToList();
    }

    private void ValidateImages(List<IFormFile>? images)
    {
        if (images == null || images.Count == 0)
        {
            return;
        }

        if (images.Count > MaxImagesPerMemory)
        {
            throw new InvalidOperationException($"Maximum {MaxImagesPerMemory} images allowed per memory.");
        }

        foreach (var image in images)
        {
            if (image.Length > MaxImageSize)
            {
                throw new InvalidOperationException($"Image size cannot exceed {MaxImageSize / (1024 * 1024)}MB.");
            }

            if (!AllowedContentTypes.Contains(image.ContentType))
            {
                throw new InvalidOperationException("Only JPEG and PNG images are allowed.");
            }
        }
    }

    private async Task<byte[]> ConvertFormFileToByteArray(IFormFile file)
    {
        using (var memoryStream = new MemoryStream())
        {
            await file.CopyToAsync(memoryStream);
            return memoryStream.ToArray();
        }
    }

    private MemoryResponseDto MapToResponseDto(Memory memory)
    {
        var dto = _mapper.Map<MemoryResponseDto>(memory);
        dto.Title = _encryptionService.Decrypt(memory.Title);
        dto.Content = _encryptionService.Decrypt(memory.Content);
        dto.Images = memory.MediaFiles
            .Select(img => new MemoryImageDto
            {
                Id = img.Id,
                ImageDataBase64 = Convert.ToBase64String(img.ImageData)
            })
            .ToList();
        return dto;
    }
}
