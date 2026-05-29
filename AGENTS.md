# Agent Coding Guidelines for WebApplication1

## Project Overview

ASP.NET Core 10 REST API with JWT authentication, swappable database layer (SQLite/Supabase), AES-256 encryption, Clean Architecture. Features time-locked letters with offline sync, memories with images, and AI-generated questions.

## Build Commands

```powershell
# Build and run
dotnet build                    # Build project
dotnet run                      # Run API (https://localhost:7001)
dotnet clean && dotnet build    # Clean and rebuild

# Publishing
dotnet publish -c Release -o ./publish  # Release build

# EF Core migrations (SQLite only)
dotnet ef migrations add <Name>
dotnet ef database update
dotnet ef database drop --force && dotnet ef database update

# Running specific test (if tests exist in future)
dotnet test --filter "FullyQualifiedName~TestClassName.MethodName"
```

**Note**: No automated tests exist; manual testing via `https://localhost:7001/scalar`.

## Configuration

Switch database provider in `appsettings.json`:

```json
"Database": { "Provider": "Sqlite" }  // or "Supabase"
```

For Supabase setup, see `docs/guides/supabase.md`.

## Architecture

```
Controllers → Services → Data (Entity models, DTOs, DbContext)
```

## File Organization

| Directory | Purpose |
|-----------|---------|
| `/Controllers` | HTTP handling, JWT extraction, response types |
| `/Services/Interfaces` | Service contracts (I-prefixed) |
| `/Services/Implementations` | Business logic |
| `/DTOs/{Feature}/` | Data transfer objects |
| `/Domains` | Entity models |
| `/Data` | DbContext, Fluent API configuration |
| `/Infrastructure` | Middleware, background workers, AutoMapper |
| `/docs` | Architecture, API, and module documentation |

## Code Style

### File Structure

Use file-scoped namespaces with implicit using:
```csharp
namespace WebApplication1.Services.Implementations;

public class LetterService : ILetterService
{
    private readonly AppDbContext _context;
    private readonly IEncryptionService _encryptionService;

    public LetterService(AppDbContext context, IEncryptionService encryptionService)
    {
        _context = context;
        _encryptionService = encryptionService;
    }
    // ...
}
```

### Imports Order

1. `System` namespaces
2. `Microsoft` namespaces
3. Third-party (Serilog, Npgsql, Scalar)
4. Project namespaces

### Naming Conventions

| Element | Convention | Example |
|---------|-----------|---------|
| Namespace | PascalCase | `WebApplication1.Services` |
| Class | PascalCase | `LetterService` |
| Interface | `I` + PascalCase | `ILetterService` |
| Method | PascalCase + `Async` | `CreateAsync` |
| Property | PascalCase | `UserId`, `CreatedAt` |
| Private field | `_camelCase` | `_context`, `_encryptionService` |
| Parameter | camelCase | `dto`, `userId`, `letterId` |
| DTO | PascalCase + suffix | `LetterResponseDto`, `CreateLetterDto` |
| Folder | PascalCase | `DTOs/Letter`, `Services/Implementations` |

### Properties and Fields

- Public properties: `{ get; set; }`
- Private dependencies: `private readonly _camelCase`
- Initialize strings as `string.Empty`:
```csharp
public string Title { get; set; } = string.Empty;
public string? Content { get; set; }
```

### Nullable Reference Types

- Nullable enabled project-wide (`<Nullable>enable</Nullable>`)
- Non-nullable reference types (strings, objects) must be initialized or marked nullable (`string?`)
- DTOs: Use nullable (`string?`) for optional fields, initialize required fields

### Controller Pattern

```csharp
[ApiController]
[Route("api/[controller]")]
[Authorize]
public class LettersController : ControllerBase
{
    private readonly ILetterService _letterService;

    public LettersController(ILetterService letterService)
    {
        _letterService = letterService;
    }

    private Guid GetUserId()
    {
        var userIdClaim = User.FindFirst("UserId")?.Value;
        if (!Guid.TryParse(userIdClaim, out var userId))
        {
            throw new UnauthorizedAccessException("Invalid user ID in token.");
        }
        return userId;
    }

    [HttpPost]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<LetterResponseDto>> CreateLetter([FromBody] CreateLetterDto dto)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        var result = await _letterService.CreateAsync(GetUserId(), dto);
        return Created(nameof(CreateLetter), result);
    }
}
```

### Service Pattern

```csharp
public class LetterService : ILetterService
{
    private readonly AppDbContext _context;
    private readonly IEncryptionService _encryptionService;

    public LetterService(AppDbContext context, IEncryptionService encryptionService)
    {
        _context = context;
        _encryptionService = encryptionService;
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

    private LetterResponseDto MapToResponseDto(Letter letter)
    {
        var isLocked = letter.UnlockDate > DateTime.UtcNow;
        return new LetterResponseDto
        {
            Id = letter.Id,
            Title = _encryptionService.Decrypt(letter.Title),
            Content = isLocked ? null : _encryptionService.Decrypt(letter.Content),
            // ...
        };
    }
}
```

### Interface Pattern

```csharp
public interface ILetterService
{
    Task<LetterResponseDto> CreateAsync(Guid userId, CreateLetterDto dto);
    Task<LetterResponseDto> UpdateAsync(Guid userId, Guid letterId, UpdateLetterDto dto);
    Task<PagedLetterResponseDto> GetPagedAsync(Guid userId, int pageSize, DateTime? cursor);
    Task<List<LetterListItemDto>> GetByStatusAsync(Guid userId, string status);
    Task<LetterResponseDto> GetByIdAsync(Guid userId, Guid letterId);
}
```

### Entity Pattern

```csharp
namespace WebApplication1.Domains;

public class Letter
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public Guid ClientGeneratedId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
    public DateTime UserCreatedAt { get; set; }
    public DateTime ServerCreatedAt { get; set; }
    public DateTime UnlockDate { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public bool IsOpened { get; set; }
    public DateTime? OpenedAt { get; set; }
}
```

### DTO Pattern

```csharp
namespace WebApplication1.DTOs.Letter;

public class LetterResponseDto
{
    public Guid Id { get; set; }
    public Guid ClientGeneratedId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Content { get; set; }
    public DateTime UserCreatedAt { get; set; }
    public DateTime ServerCreatedAt { get; set; }
    public DateTime UnlockDate { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public bool IsOpened { get; set; }
    public DateTime? OpenedAt { get; set; }
    public bool IsLocked { get; set; }
}
```

## Error Handling

All exceptions handled by `GlobalExceptionMiddleware`:

| Exception | HTTP Status | Usage |
|-----------|-------------|-------|
| `InvalidOperationException` | 400 | Business rule violations |
| `ArgumentException` | 400 | Invalid arguments |
| `UnauthorizedAccessException` | 401 | Auth failures |
| `KeyNotFoundException` | 404 | Resource not found |
| `Exception` | 500 | Unexpected errors |

Log errors using Serilog in services:
```csharp
Log.Error(exception, "An error occurred: {Message}", exception.Message);
```

## Database Guidelines

- Use `async Task<T>` throughout
- Use `FirstOrDefaultAsync` for single lookups
- Use `AsNoTracking()` for read-only queries
- Always index: `Id`, `UserId`, `ClientGeneratedId`, query fields
- Use `QuerySplittingBehavior.SplitQuery` for EF Core
- **Migrations**: Only for SQLite; Supabase uses manual schema

### Fluent API Configuration

```csharp
modelBuilder.Entity<Letter>(entity =>
{
    entity.HasKey(e => e.Id);
    entity.Property(e => e.Id).ValueGeneratedNever();
    entity.Property(e => e.Title).IsRequired().HasMaxLength(500);
    entity.HasIndex(e => e.UserId);
    entity.HasIndex(e => e.ClientGeneratedId);
});
```

## Pagination

Cursor-based using `ServerCreatedAt`:
```csharp
var items = await query
    .OrderByDescending(x => x.ServerCreatedAt)
    .Take(pageSize + 1)
    .ToListAsync();

var hasMore = items.Count > pageSize;
if (hasMore) items = items.Take(pageSize).ToList();

var nextCursor = items.Count > 0 ? (DateTime?)items.Last().ServerCreatedAt : null;

return new PagedResponseDto { Items = dtos, NextCursor = nextCursor, HasMore = hasMore };
```

## Offline Sync Pattern

Entities (Letter, Memory) support offline sync via idempotent operations:
1. Client generates `ClientGeneratedId` (Guid)
2. Service checks duplicates using `ClientGeneratedId + UserId`
3. Return existing if found, otherwise create with `ServerCreatedAt`

## Encryption

Letters and Memories are encrypted using AES-256. Configure in `appsettings.json`:
```json
"Encryption": { "Key": "your-32-character-encryption-key!!" }
```

Encrypt on create/update, decrypt on retrieval:
```csharp
Title = _encryptionService.Encrypt(dto.Title.Trim()),
Content = _encryptionService.Decrypt(letter.Title),
```

**Important**: Key must be 32+ characters; changing key makes existing data unreadable.

## Validation

- Use `[Required]`, `[StringLength]`, `[EmailAddress]` attributes on DTOs
- Validate in controller with `ModelState.IsValid`
- Business validation in service layer via exceptions

## Dependency Injection

Register services in `Program.cs`:
```csharp
builder.Services.AddScoped<ILetterService, LetterService>();
builder.Services.AddSingleton<IEncryptionService, EncryptionService>();
builder.Services.AddHttpClient<IAIQuestionGenerator, GeminiQuestionGenerator>()
    .ConfigureHttpClient(client => client.Timeout = TimeSpan.FromSeconds(90));
```

## Background Services

Use `IHostedService` for background processing:
```csharp
builder.Services.AddSingleton<IQuestionGenerationQueue, QuestionGenerationQueue>();
builder.Services.AddHostedService<QuestionGenerationBackgroundService>();
```
