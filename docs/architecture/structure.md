# WebApplication1 API Structure

## Project Overview

A RESTful API built with ASP.NET Core 10 that provides time-locked letters, journal memories with images, and AI-generated reflective questions.

### Tech Stack
- **Framework**: ASP.NET Core 10
- **Database**: SQLite or Supabase (configurable via appsettings.json)
- **Authentication**: JWT Bearer tokens
- **Logging**: Serilog
- **API Docs**: Scalar/OpenAPI

### Base URLs
- **HTTPS**: https://localhost:7001
- **HTTP**: http://localhost:5000
- **Scalar UI**: https://localhost:7001/scalar

---

## Project Structure

```
WebApplication1/
├── Controllers/           # API endpoint handlers
│   ├── AuthController.cs      # Authentication endpoints
│   ├── LettersController.cs   # Letter CRUD operations
│   ├── MemoryController.cs   # Memory CRUD operations
│   └── QuestionController.cs # Question retrieval/answering
├── Services/
│   ├── Interfaces/           # Service contracts
│   │   ├── IUserService.cs
│   │   ├── ILetterService.cs
│   │   ├── IMemoryService.cs
│   │   ├── IQuestionService.cs
│   │   ├── IAIQuestionGenerator.cs
│   │   └── IQuestionGenerationQueue.cs
│   └── Implementations/      # Business logic
│       ├── UserService.cs
│       ├── LetterService.cs
│       ├── MemoryService.cs
│       ├── QuestionService.cs
│       ├── GeminiQuestionGenerator.cs
│       └── QuestionGenerationQueue.cs
├── DTOs/                  # Data Transfer Objects
│   ├── Auth/
│   │   ├── RegisterDto.cs
│   │   ├── LoginDto.cs
│   │   ├── ChangePasswordDto.cs
│   │   ├── ForgotPasswordDto.cs
│   │   └── AuthResponseDto.cs
│   ├── Letter/
│   │   ├── CreateLetterDto.cs
│   │   ├── UpdateLetterDto.cs
│   │   ├── LetterResponseDto.cs
│   │   ├── LetterListItemDto.cs
│   │   └── PagedLetterResponseDto.cs
│   ├── Memory/
│   │   └── ...
│   └── Question/
│       └── ...
├── Domains/               # Entity models
│   ├── User.cs
│   ├── Letter.cs
│   ├── Memory.cs
│   ├── MemoryImage.cs
│   └── Question.cs
├── Data/
│   └── AppDbContext.cs   # EF Core DbContext with Fluent API config
├── Infrastructure/
│   ├── Middleware/
│   │   └── GlobalExceptionMiddleware.cs
│   ├── Background/
│   │   └── QuestionGenerationBackgroundService.cs
│   └── Mapping/
│       └── MappingProfile.cs
├── Migrations/            # EF Core migrations
├── docs/                  # Documentation (API, architecture, modules)
├── Properties/
│   └── launchSettings.json
├── Program.cs             # Application entry point, DI registration
├── appsettings.json       # Configuration
├── README.md
└── AGENTS.md              # Agent coding guidelines
```

---

## Module Architecture

Each module follows Clean Architecture:

```
┌─────────────┐     ┌─────────────┐     ┌─────────────┐
│ Controller  │ ──▶ │  Service    │ ──▶ │   Data      │
│   (HTTP)    │     │  (Logic)    │     │ (EF Core)   │
└─────────────┘     └─────────────┘     └─────────────┘
      │                   │                    │
      │              ┌────┴────┐               │
      └─────────────▶│   DTOs   │◀──────────────┘
                     └─────────┘
```

### Data Flow
1. Client sends HTTP request
2. Controller validates request, extracts user ID from JWT
3. Controller calls service method with user ID + DTO
4. Service validates business rules, throws exceptions if invalid
5. Service interacts with DbContext for database operations
6. Service returns DTO response
7. Controller returns appropriate HTTP status + body
8. GlobalExceptionMiddleware catches any exceptions

---

## Authentication Module

### Endpoints

| Method | Endpoint | Auth | Description |
|--------|----------|------|-------------|
| POST | /api/auth/register | No | Register new user |
| POST | /api/auth/login | No | Login, get JWT |
| POST | /api/auth/change-password | Yes | Change password |
| POST | /api/auth/forgot-password | No | Reset password |
| DELETE | /api/auth/delete-all-users | No | Delete all (dev only) |

### JWT Token Structure
```json
{
  "UserId": "b5a7c8e1-2f3a-4d5b-8c9e-1a2f3c4d5e6f",
  "email": "user@example.com",
  "name": "username",
  "exp": 1741521045
}
```

### Token Usage
```http
Authorization: Bearer eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...
```

### JWT Configuration (appsettings.json)
```json
{
  "Jwt": {
    "Key": "your-super-secret-key-min-32-chars-long-here!!!",
    "Issuer": "WebApplication1",
    "Audience": "WebApplication1Users",
    "ExpirationMinutes": 10080
  }
}
```

---

## Letters Module

### Purpose
Store time-locked letters that can only be viewed after a specified unlock date. Supports offline sync via client-generated IDs.

### Offline Sync Support
Letters support offline sync with the following pattern:
- **ClientGeneratedId**: Client-generated GUID for idempotent create operations
- **UserCreatedAt**: Timestamp from the client's perspective
- **ServerCreatedAt**: Timestamp when server processed the request
- **Idempotent Create**: If a letter with the same ClientGeneratedId + UserId exists, returns the existing letter

### Endpoints

| Method | Endpoint | Auth | Description |
|--------|----------|------|-------------|
| POST | /api/letters | Yes | Create letter |
| PUT | /api/letters/{id} | Yes | Update letter (before unlock) |
| GET | /api/letters | Yes | List letters (paginated) |
| GET | /api/letters/{id} | Yes | Get single letter |
| GET | /api/letters/by-status/{status} | Yes | Filter by lock status |

### Create Letter Request
```json
{
  "clientGeneratedId": "b5a7c8e1-2f3a-4d5b-8c9e-1a2f3c4d5e6f",
  "title": "Letter to my future self",
  "content": "Remember to pursue your dreams...",
  "createdAt": "2026-03-01T12:00:00Z",
  "unlockDate": "2026-12-31T23:59:59Z"
}
```

### Letter Lifecycle
1. **Create** - Letter created with future UnlockDate
2. **Locked** - Cannot view content, can edit
3. **Unlocked** - Can view content, cannot edit
4. **Opened** - Marked when first viewed after unlock

### Key Business Rules
- ClientGeneratedId required for offline sync support
- UnlockDate must be in the future when creating
- Cannot update after unlock date
- Content hidden for locked letters (returns null)
- First view of unlocked letter sets IsOpened = true

---

## Memory Module

### Purpose
Journal entries with emoji categorization and optional images.

### Endpoints

| Method | Endpoint | Auth | Description |
|--------|----------|------|-------------|
| POST | /api/memory | Yes | Create memory |
| PUT | /api/memory/{id} | Yes | Update memory |
| GET | /api/memory | Yes | List memories (paginated) |
| GET | /api/memory/{id} | Yes | Get single memory |
| GET | /api/memory/random | Yes | Get random memory |
| GET | /api/memory/by-emoji/{emoji} | Yes | Filter by emoji |
| GET | /api/memory/by-date-range | Yes | Filter by date range |

### Memory Features
- Client-generated ID for offline sync support
- Emoji categorization
- Multiple images (max 3, JPEG/PNG, 5MB each)
- Content > 250 chars triggers AI question generation

---

## Questions Module

### Purpose
AI-generated reflective questions based on memories.

### Endpoints

| Method | Endpoint | Auth | Description |
|--------|----------|------|-------------|
| GET | /api/questions/by-memory/{memoryId} | Yes | Get questions for memory |
| GET | /api/questions/{questionId} | Yes | Get single question |
| PUT | /api/questions/{questionId}/answer | Yes | Create/update answer |

### How Questions Are Generated
1. Memory created/updated with content > 250 chars
2. MemoryId enqueued to Channel<Guid>
3. Background service dequeues and calls Gemini API
4. 3 questions saved to database
5. User retrieves via API

### Answer Upsert Behavior
- First call: Creates answer, sets IsAnswered=true, AnsweredAt=UtcNow
- Subsequent calls: Updates answer, refreshes AnsweredAt

---

## Database Schema

### Users Table
| Column | Type | Constraints |
|--------|------|-------------|
| Id | GUID | PK |
| Username | TEXT | Unique, 100 max |
| Email | TEXT | Unique, 256 max |
| PasswordHash | TEXT | Required |
| CreatedAt | DATETIME | Required |

### Letters Table
| Column | Type | Constraints |
|--------|------|-------------|
| Id | GUID | PK |
| UserId | GUID | FK → Users, Index |
| ClientGeneratedId | GUID | Index |
| Title | TEXT | 500 max |
| Content | TEXT | 10000 max |
| UserCreatedAt | DATETIME | Client timestamp |
| ServerCreatedAt | DATETIME | Server timestamp, Index |
| UnlockDate | DATETIME | Index |
| UpdatedAt | DATETIME | Nullable |
| IsOpened | BOOLEAN | Default false |
| OpenedAt | DATETIME | Nullable |

### Memories Table
| Column | Type | Constraints |
|--------|------|-------------|
| Id | GUID | PK |
| UserId | GUID | FK → Users, Index |
| ClientGeneratedId | GUID | Index |
| Title | TEXT | 120 max |
| Content | TEXT | 5000 max |
| Emoji | TEXT | 10 max, Index |
| UserCreatedAt | DATETIME | Client timestamp, Index |
| ServerCreatedAt | DATETIME | Server timestamp |

### MemoryImages Table
| Column | Type | Constraints |
|--------|------|-------------|
| Id | GUID | PK |
| MemoryId | GUID | FK → Memories (Cascade) |
| ImageData | TEXT | Base64, Required |

### Questions Table
| Column | Type | Constraints |
|--------|------|-------------|
| Id | GUID | PK |
| MemoryId | GUID | FK → Memories (Cascade) |
| Content | TEXT | 1000 max (AI-generated) |
| Answer | TEXT | 5000 max, Nullable |
| IsAnswered | BOOLEAN | Default false |
| CreatedAt | DATETIME | Index |
| AnsweredAt | DATETIME | Nullable |

---

## Error Handling

### Global Exception Middleware
All exceptions caught and converted to HTTP responses:

```json
{
  "error": "Error message",
  "timestamp": "2026-03-20T12:00:00Z"
}
```

### Exception → Status Code Mapping

| Exception | HTTP Status | Example |
|-----------|-------------|---------|
| InvalidOperationException | 400 | Validation failure |
| ArgumentException | 400 | Invalid argument |
| UnauthorizedAccessException | 401 | Not owner |
| KeyNotFoundException | 404 | Resource not found |
| Exception | 500 | Unexpected error |

### Common Error Messages

| Status | Message | When |
|--------|---------|------|
| 400 | UnlockDate must be in the future | Letter creation |
| 400 | Cannot update a letter after its unlock date | Letter update |
| 400 | Status must be 'locked' or 'unlocked' | Letter filter |
| 401 | Unauthorized access. | Invalid JWT |
| 401 | You can only update your own letters | Ownership check |
| 404 | Resource not found. | Not found |
| 500 | An unexpected error occurred. | Server error |

---

## Configuration

### appsettings.json Structure
```json
{
  "Logging": {
    "LogLevel": {
      "Default": "Information",
      "Microsoft.AspNetCore": "Warning",
      "Microsoft.EntityFrameworkCore": "Information"
    }
  },
  "Database": {
    "Provider": "Sqlite"
  },
  "ConnectionStrings": {
    "DefaultConnection": "Data Source=Data\\app.db;",
    "SupabaseConnection": "Host=db.xxx.supabase.co;Port=5432;Database=postgres;Username=postgres;Password=xxx"
  },
  "Jwt": {
    "Key": "...",
    "Issuer": "WebApplication1",
    "Audience": "WebApplication1Users",
    "ExpirationMinutes": 10080
  },
  "Serilog": {
    "MinimumLevel": "Information"
  },
  "Gemini": {
    "ApiKey": "...",
    "Model": "gemini-2.5-flash-lite"
  }
}
```

### Database Provider Switching
Change `Database:Provider` in appsettings.json:

```json
"Database": {
  "Provider": "Sqlite"  // or "Supabase"
}
```

| Provider | Connection String | Package |
|---------|-------------------|---------|
| Sqlite | `DefaultConnection` | `Microsoft.EntityFrameworkCore.Sqlite` |
| Supabase | `SupabaseConnection` | `Npgsql.EntityFrameworkCore.PostgreSQL` |

For Supabase setup, see [guides/supabase.md](../guides/supabase.md).

**Note**: EF Core migrations only work for SQLite. For Supabase, manually create the schema (see [guides/supabase.md](../guides/supabase.md)).

---

## Dependency Injection

### Service Lifetimes

| Registration | Lifetime | Use Case |
|--------------|----------|----------|
| AddScoped | Per-request | Services, DbContext |
| AddSingleton | Application-wide | QuestionGenerationQueue |
| AddHostedService | Background | QuestionGenerationBackgroundService |
| AddHttpClient | Per-request | AI generators |

### Program.cs DI Setup
```csharp
// Database
builder.Services.AddDbContext<AppDbContext>(options => ...);

// Services
builder.Services.AddScoped<IUserService, UserService>();
builder.Services.AddScoped<ILetterService, LetterService>();
builder.Services.AddScoped<IMemoryService, MemoryService>();
builder.Services.AddScoped<IQuestionService, QuestionService>();

// Background processing
builder.Services.AddSingleton<IQuestionGenerationQueue, QuestionGenerationQueue>();
builder.Services.AddHostedService<QuestionGenerationBackgroundService>();

// External APIs
builder.Services.AddHttpClient<IAIQuestionGenerator, GeminiQuestionGenerator>()
    .ConfigureHttpClient(client => client.Timeout = TimeSpan.FromSeconds(90)));
```

---

## Pagination Pattern

### Cursor-Based Pagination
Used for all list endpoints.

**Request:**
```
GET /api/letters?pageSize=10&cursor=2026-03-01T12:00:00Z
```

**Response:**
```json
{
  "items": [...],
  "nextCursor": "2026-02-28T08:30:00Z",
  "hasMore": true
}
```

**Implementation:**
1. Take `pageSize + 1` items
2. If more than pageSize, set `hasMore = true`
3. Trim results to pageSize
4. Return last item's CreatedAt as nextCursor

---

## Logging

### Serilog Configuration
Structured logging to console and file.

```csharp
Log.Information("Creating letter for user {UserId}", userId);
Log.Error(exception, "Failed to generate questions for memory {MemoryId}", memoryId);
```

### Log Output
- Console: Real-time output
- File: `logs/log.txt` (rolling daily)

---

## API Response Patterns

### Success Response
```json
{
  "id": "...",
  "data": "..."
}
```

### Error Response
```json
{
  "error": "Error message",
  "timestamp": "2026-03-20T12:00:00Z"
}
```

### Pagination Response
```json
{
  "items": [...],
  "nextCursor": "...",
  "hasMore": true
}
```

---

## Security Measures

1. **JWT Authentication** - All protected endpoints require valid token
2. **Ownership Validation** - Users can only access their own data
3. **Input Validation** - Data Annotations on DTOs
4. **SQL Injection Prevention** - EF Core parameterized queries
5. **Content Hiding** - Locked letters show null content
6. **Password Hashing** - ASP.NET Identity PasswordHasher
7. **No Info Leakage** - Global exception middleware sanitizes errors
8. **UTC Timestamps** - Consistent timezone handling

---

## Development Workflow

### Creating a New Feature

1. **Create Domain Entity** in `/Domains/`
2. **Add DbSet** in `AppDbContext.cs`
3. **Configure in Fluent API** in `OnModelCreating`
4. **Create DTOs** in `/DTOs/{Feature}/`
5. **Create Interface** in `/Services/Interfaces/`
6. **Create Implementation** in `/Services/Implementations/`
7. **Create Controller** in `/Controllers/`
8. **Add DI Registration** in `Program.cs`
9. **Create Migration**: `dotnet ef migrations add AddFeature`
10. **Update Documentation**

### Code Review Checklist
- [ ] Controller has `[Authorize]` if needed
- [ ] Service validates business rules
- [ ] Exceptions thrown for error cases
- [ ] DTOs have validation attributes
- [ ] Ownership check on all data access
- [ ] Async/await used throughout
- [ ] Pagination for list endpoints
- [ ] Logging for important operations
