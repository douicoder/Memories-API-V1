using AutoMapper;
using Microsoft.EntityFrameworkCore;
using WebApplication1.Data;
using WebApplication1.Domains;
using WebApplication1.DTOs.Letter;
using WebApplication1.Services.Interfaces;

namespace WebApplication1.Services.Implementations;

public class LetterService : ILetterService
{
    private readonly AppDbContext _context;
    private readonly IEncryptionService _encryptionService;
    private readonly IMapper _mapper;

    public LetterService(AppDbContext context, IEncryptionService encryptionService, IMapper mapper)
    {
        _context = context;
        _encryptionService = encryptionService;
        _mapper = mapper;
    }

    public async Task<LetterResponseDto> CreateAsync(Guid userId, CreateLetterDto dto)
    {
        var existing = await _context.Letters
            .AsNoTracking()
            .FirstOrDefaultAsync(l =>
                l.ClientGeneratedId == dto.ClientGeneratedId &&
                l.UserId == userId);

        if (existing != null)
        {
            return await GetByIdAsync(userId, existing.Id);
        }

        if (dto.UnlockDate <= DateTime.UtcNow)
        {
            throw new InvalidOperationException("UnlockDate must be in the future.");
        }

        var letter = new Letter
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            ClientGeneratedId = dto.ClientGeneratedId,
            Title = _encryptionService.Encrypt(dto.Title.Trim()),
            Content = _encryptionService.Encrypt(dto.Content.Trim()),
            UserCreatedAt = dto.CreatedAt,
            ServerCreatedAt = DateTime.UtcNow,
            UnlockDate = dto.UnlockDate,
            IsOpened = false
        };

        _context.Letters.Add(letter);
        await _context.SaveChangesAsync();

        return MapToResponseDto(letter);
    }

    public async Task<LetterResponseDto> UpdateAsync(Guid userId, Guid letterId, UpdateLetterDto dto)
    {
        var letter = await _context.Letters.FirstOrDefaultAsync(l => l.Id == letterId);

        if (letter == null)
        {
            throw new KeyNotFoundException("Letter not found.");
        }

        if (letter.UserId != userId)
        {
            throw new UnauthorizedAccessException("You can only update your own letters.");
        }

        if (letter.UnlockDate <= DateTime.UtcNow)
        {
            throw new InvalidOperationException("Cannot update a letter after its unlock date.");
        }

        if (!string.IsNullOrWhiteSpace(dto.Title))
        {
            letter.Title = _encryptionService.Encrypt(dto.Title.Trim());
        }

        if (!string.IsNullOrWhiteSpace(dto.Content))
        {
            letter.Content = _encryptionService.Encrypt(dto.Content.Trim());
        }

        letter.UpdatedAt = DateTime.UtcNow;

        _context.Letters.Update(letter);
        await _context.SaveChangesAsync();

        return MapToResponseDto(letter);
    }

    public async Task<PagedLetterResponseDto> GetPagedAsync(Guid userId, int pageSize, DateTime? cursor)
    {
        if (pageSize <= 0 || pageSize > 50)
        {
            pageSize = 10;
        }

        var query = _context.Letters
            .Where(l => l.UserId == userId);

        if (cursor.HasValue)
        {
            query = query.Where(l => l.ServerCreatedAt < cursor.Value);
        }

        var letters = await query
            .OrderByDescending(l => l.ServerCreatedAt)
            .Take(pageSize + 1)
            .ToListAsync();

        var hasMore = letters.Count > pageSize;
        if (hasMore)
        {
            letters = letters.Take(pageSize).ToList();
        }

        var dtos = letters.Select(l => 
        {
            var dto = _mapper.Map<LetterListItemDto>(l);
            dto.Title = _encryptionService.Decrypt(l.Title);
            dto.IsLocked = l.UnlockDate > DateTime.UtcNow;
            return dto;
        }).ToList();

        var nextCursor = letters.Count > 0 ? (DateTime?)letters.Last().ServerCreatedAt : null;

        return new PagedLetterResponseDto
        {
            Items = dtos,
            NextCursor = nextCursor,
            HasMore = hasMore
        };
    }

    public async Task<List<LetterListItemDto>> GetByStatusAsync(Guid userId, string status)
    {
        if (string.IsNullOrWhiteSpace(status))
        {
            throw new InvalidOperationException("Status cannot be empty.");
        }

        var normalizedStatus = status.ToLowerInvariant();
        if (normalizedStatus != "locked" && normalizedStatus != "unlocked")
        {
            throw new InvalidOperationException("Status must be 'locked' or 'unlocked'.");
        }

        var now = DateTime.UtcNow;
        IQueryable<Domains.Letter> query = _context.Letters.Where(l => l.UserId == userId);

        if (normalizedStatus == "locked")
        {
            query = query.Where(l => l.UnlockDate > now);
        }
        else
        {
            query = query.Where(l => l.UnlockDate <= now);
        }

        var letters = await query
            .OrderByDescending(l => l.ServerCreatedAt)
            .ToListAsync();

        return letters.Select(l => 
        {
            var dto = _mapper.Map<LetterListItemDto>(l);
            dto.Title = _encryptionService.Decrypt(l.Title);
            dto.IsLocked = l.UnlockDate > now;
            return dto;
        }).ToList();
    }

    public async Task<LetterResponseDto> GetByIdAsync(Guid userId, Guid letterId)
    {
        var letter = await _context.Letters.FirstOrDefaultAsync(l => l.Id == letterId);

        if (letter == null)
        {
            throw new KeyNotFoundException("Letter not found.");
        }

        if (letter.UserId != userId)
        {
            throw new UnauthorizedAccessException("You can only view your own letters.");
        }

        var isLocked = letter.UnlockDate > DateTime.UtcNow;

        if (isLocked)
        {
            var lockedDto = _mapper.Map<LetterResponseDto>(letter);
            lockedDto.Title = _encryptionService.Decrypt(letter.Title);
            lockedDto.Content = null;
            lockedDto.IsLocked = true;
            return lockedDto;
        }

        if (!letter.IsOpened)
        {
            letter.IsOpened = true;
            letter.OpenedAt = DateTime.UtcNow;
            _context.Letters.Update(letter);
            await _context.SaveChangesAsync();
        }

        return MapToResponseDto(letter);
    }

    private LetterResponseDto MapToResponseDto(Letter letter)
    {
        var isLocked = letter.UnlockDate > DateTime.UtcNow;
        var dto = _mapper.Map<LetterResponseDto>(letter);
        dto.Title = _encryptionService.Decrypt(letter.Title);
        dto.Content = isLocked ? null : _encryptionService.Decrypt(letter.Content);
        dto.IsLocked = isLocked;
        return dto;
    }
}
