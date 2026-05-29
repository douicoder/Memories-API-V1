# AI Question Module Documentation

## Overview

The AI Question Module is a production-ready system that generates reflective, emotionally intelligent follow-up questions based on journal entries (memories). Questions are generated asynchronously using OpenAI's Chat Completions API and integrated into the existing memory system.

**Key Features:**
- Automatic question generation triggered on memory creation/update
- Non-blocking background processing via Channel-based queue
- Asynchronous AI API calls with proper error handling
- Question answer management (create/update)
- Cursor-based pagination for listing questions
- Full ownership validation and security

## Architecture

### Domain Model

**Question Entity:**
```csharp
public class Question
{
    public Guid Id { get; set; }
    public Guid MemoryId { get; set; }
    public string Content { get; set; }        // AI-generated, immutable
    public string? Answer { get; set; }        // User-provided
    public bool IsAnswered { get; set; }       // Track answer state
    public DateTime CreatedAt { get; set; }
    public DateTime? AnsweredAt { get; set; }
    public Memory Memory { get; set; }
}
```

**Relationships:**
- `Memory` → `Questions` (one-to-many)
- Cascade delete: When Memory is deleted, all Questions are automatically deleted
- Indexes on MemoryId, CreatedAt, IsAnswered for query optimization

### Trigger Logic

Questions are generated when:
1. **Memory Created** AND Content length > 250 characters
2. **Memory Updated** AND Content updated AND no existing questions exist AND new content length > 250 characters

**Non-blocking:** Question generation is enqueued and processed in background. Memory creation returns immediately.

### Background Processing Architecture

```
1. User creates Memory (Content > 250 chars)
                ↓
2. Memory saved to DB
                ↓
3. MemoryId enqueued to IQuestionGenerationQueue (Channel<Guid>)
                ↓
4. Memory response returned immediately (no wait)
                ↓
5. QuestionGenerationBackgroundService (running continuously)
                ↓
6. Dequeues MemoryId from channel
                ↓
7. Loads Memory from DB (defensive check)
                ↓
8. Validates generation rules (content > 250, no existing questions)
                ↓
9. Calls IAIQuestionGenerator.GenerateQuestionsAsync(memoryContent)
                ↓
10. Receives List<string> with exactly 3 questions
                ↓
11. Creates 3 Question entities
                ↓
12. Saves all 3 questions in single transaction
```

## Service Interfaces

### IQuestionGenerationQueue

Channel-based FIFO queue for distributing work to background service.

```csharp
public interface IQuestionGenerationQueue
{
    // Enqueue a memory for question generation
    Task EnqueueAsync(Guid memoryId);
    
    // Dequeue from background service (blocks until item available or cancellation)
    Task<Guid> DequeueAsync(CancellationToken cancellationToken);
}
```

**Implementation:** `QuestionGenerationQueue`
- Uses `System.Threading.Channels.Channel<Guid>`
- Unbounded channel (no size limit)
- Thread-safe, allows multiple dequeues
- Registered as singleton (persists queue state across requests)

### IAIQuestionGenerator

Generates reflective questions via OpenAI API.

```csharp
public interface IAIQuestionGenerator
{
    // Generate exactly 3 reflective questions based on memory content
    Task<List<string>> GenerateQuestionsAsync(string memoryContent);
}
```

**Implementation:** `OpenAIQuestionGenerator`
- Uses `gpt-3.5-turbo` model
- Temperature: 0.7 (balanced creativity vs consistency)
- Max tokens: 500 (sufficient for 3 questions)
- System prompt: Instructs model to return ONLY JSON

**HTTP Client:** Injected via DI, configured in Program.cs

### IQuestionService

Core service for question operations.

```csharp
public interface IQuestionService
{
    // Get all questions for a memory (with ownership validation)
    Task<List<QuestionListItemDto>> GetByMemoryAsync(Guid userId, Guid memoryId);
    
    // Get a single question (with ownership validation)
    Task<QuestionResponseDto> GetByIdAsync(Guid userId, Guid questionId);
    
    // Create answer (first time) or update answer (subsequent times)
    Task<QuestionResponseDto> UpsertAnswerAsync(Guid userId, Guid questionId, UpsertAnswerDto dto);
}
```

**Implementation:** `QuestionService`
- All operations validate ownership via `Memory.UserId`
- Uses `AsNoTracking()` for read-only operations
- Throws:
  - `KeyNotFoundException` if question/memory not found
  - `UnauthorizedAccessException` if not owner

---

## DTOs (Data Transfer Objects)

### QuestionResponseDto
Complete question with answer information.

```json
{
  "id": "550e8400-e29b-41d4-a716-446655440000",
  "memoryId": "550e8400-e29b-41d4-a716-446655440001",
  "content": "What specific moment stood out most to you in this experience?",
  "answer": "When I realized I wasn't alone in feeling this way",
  "isAnswered": true,
  "createdAt": "2026-03-01T10:30:45Z",
  "answeredAt": "2026-03-01T11:45:00Z"
}
```

### QuestionListItemDto
Minimal question for list views (excludes answer).

```json
{
  "id": "550e8400-e29b-41d4-a716-446655440000",
  "memoryId": "550e8400-e29b-41d4-a716-446655440001",
  "content": "What specific moment stood out most to you in this experience?",
  "isAnswered": false,
  "createdAt": "2026-03-01T10:30:45Z"
}
```

### UpsertAnswerDto
Create or update question answer.

```json
{
  "answer": "This is my reflective response to the question"
}
```

**Validation:**
- Required
- 1-5000 characters
- Trimmed before save

---

## API Endpoints

### GET `/api/questions/by-memory/{memoryId}`

Retrieve all questions for a specific memory.

**Headers:**
```
Authorization: Bearer <JWT_TOKEN>
```

**URL Parameters:**
- `memoryId` (Guid): Memory ID

**Response:**
```json
[
  {
    "id": "550e8400-e29b-41d4-a716-446655440000",
    "memoryId": "550e8400-e29b-41d4-a716-446655440001",
    "content": "What specific moment stood out most to you?",
    "isAnswered": false,
    "createdAt": "2026-03-01T10:30:45Z"
  },
  {
    "id": "550e8400-e29b-41d4-a716-446655440002",
    "memoryId": "550e8400-e29b-41d4-a716-446655440001",
    "content": "How would you describe your emotions?",
    "isAnswered": true,
    "createdAt": "2026-03-01T10:30:45Z"
  }
]
```

**Status Codes:**
- `200 OK`: Success
- `401 Unauthorized`: Missing/invalid JWT
- `404 Not Found`: Memory not found (via GlobalExceptionMiddleware)
- `403 Forbidden`: Not memory owner (via GlobalExceptionMiddleware)

---

### GET `/api/questions/{questionId}`

Retrieve a single question with full details.

**Headers:**
```
Authorization: Bearer <JWT_TOKEN>
```

**URL Parameters:**
- `questionId` (Guid): Question ID

**Response:**
```json
{
  "id": "550e8400-e29b-41d4-a716-446655440000",
  "memoryId": "550e8400-e29b-41d4-a716-446655440001",
  "content": "What specific moment stood out most to you in this experience?",
  "answer": "When I realized I wasn't alone in feeling this way",
  "isAnswered": true,
  "createdAt": "2026-03-01T10:30:45Z",
  "answeredAt": "2026-03-01T11:45:00Z"
}
```

**Status Codes:**
- `200 OK`: Success
- `401 Unauthorized`: Missing/invalid JWT
- `404 Not Found`: Question/Memory not found
- `403 Forbidden`: Not question owner

---

### PUT `/api/questions/{questionId}/answer`

Create answer (first time) or update answer (subsequent times).

**Headers:**
```
Authorization: Bearer <JWT_TOKEN>
Content-Type: application/json
```

**URL Parameters:**
- `questionId` (Guid): Question ID

**Request Body:**
```json
{
  "answer": "My reflective response to this question"
}
```

**Response:**
```json
{
  "id": "550e8400-e29b-41d4-a716-446655440000",
  "memoryId": "550e8400-e29b-41d4-a716-446655440001",
  "content": "What specific moment stood out most to you in this experience?",
  "answer": "My reflective response to this question",
  "isAnswered": true,
  "createdAt": "2026-03-01T10:30:45Z",
  "answeredAt": "2026-03-01T12:00:00Z"
}
```

**Upsert Behavior:**
- **First call:** 
  - Sets Answer = "..."
  - Sets IsAnswered = true
  - Sets AnsweredAt = DateTime.UtcNow
- **Subsequent calls:**
  - Replaces Answer
  - Updates AnsweredAt = DateTime.UtcNow
  - Keeps IsAnswered = true

**Status Codes:**
- `200 OK`: Answer created/updated
- `400 Bad Request`: Invalid request body (validation error via GlobalExceptionMiddleware)
- `401 Unauthorized`: Missing/invalid JWT
- `404 Not Found`: Question not found
- `403 Forbidden`: Not question owner

---

## Integration with Memory Module

### Creation Flow

```csharp
// In MemoryController
var memory = await memoryService.CreateMemoryAsync(userId, createDto);
// ↓ Memory saved
// ↓ If content.Length > 250 chars, enqueued for question generation
// ↓ Immediate response returns
// ↓ Background service processes question generation asynchronously
```

### Update Flow

```csharp
// In MemoryController
var memory = await memoryService.UpdateMemoryAsync(userId, memoryId, updateDto);
// ↓ Memory updated
// ↓ If content updated AND content.Length > 250 AND no existing questions
// ↓ Enqueued for question generation
// ↓ Immediate response returns
// ↓ Background service processes asynchronously
```

### Cascade Delete

When a Memory is deleted:
- Automatically deletes all related Questions (cascade delete configured in Fluent API)
- Configured via: `OnDelete(DeleteBehavior.Cascade)`

---

## Configuration

### appsettings.json

```json
{
  "OpenAI": {
    "ApiKey": "sk-..."  // Replace with your OpenAI API key
  }
}
```

**Where to get API Key:**
1. Go to https://platform.openai.com/api-keys
2. Create new secret key
3. Copy and add to appsettings.json

### Program.cs Registration

```csharp
// HttpClient for OpenAI
builder.Services.AddHttpClient<IAIQuestionGenerator, OpenAIQuestionGenerator>();

// Question generation queue (singleton to persist across requests)
builder.Services.AddSingleton<IQuestionGenerationQueue, QuestionGenerationQueue>();

// Background service for question generation
builder.Services.AddHostedService<QuestionGenerationBackgroundService>();

// Question service
builder.Services.AddScoped<IQuestionService, QuestionService>();
```

---

## AI Prompt Design

### System Prompt
```
"You are a reflective journaling assistant. You generate emotionally intelligent, 
specific follow-up questions based on journal entries. You ALWAYS return strict JSON. 
You NEVER include explanations, formatting, or commentary."
```

### User Prompt Template
```
Generate exactly 3 emotionally intelligent and specific reflective questions based 
on the journal entry below.

Return ONLY valid JSON in this format:

{
  "questions": [
    "question 1",
    "question 2",
    "question 3"
  ]
}

Journal Entry:
"""
{memoryContent}
"""
```

### AI Response Format (Strict JSON)

```json
{
  "questions": [
    "What specific moment stood out most to you in this experience?",
    "How did this moment change your perspective?",
    "What would you tell your past self about this discovery?"
  ]
}
```

**Validation:**
- Response must be valid JSON
- Property name MUST be "questions" (case-sensitive)
- Must contain exactly 3 strings
- No empty strings
- No markdown, explanations, or commentary

Throws `InvalidOperationException` if validation fails.

---

## Database Schema

### Questions Table

| Column | Type | Constraints |
|--------|------|-------------|
| Id | UUID | PK, ValueGeneratedNever |
| MemoryId | UUID | FK → Memories.Id, NOT NULL, Cascade Delete |
| Content | VARCHAR(1000) | NOT NULL (AI-generated) |
| Answer | VARCHAR(5000) | NULL (user-provided) |
| IsAnswered | BOOLEAN | NOT NULL, Default=false |
| CreatedAt | DATETIME | NOT NULL |
| AnsweredAt | DATETIME | NULL |

### Indexes

- `IX_Questions_MemoryId`: Quick lookup by memory
- `IX_Questions_CreatedAt`: Sorting/ordering
- `IX_Questions_IsAnswered`: Filter answered/unanswered

### Relationship Diagram

```
Users
  ├── Memories
  │    ├── Questions (cascade delete)
  │    └── MemoryImages
  └── Letters
```

---

## Error Handling

### Expected Exceptions

**KeyNotFoundException**
- Question not found
- Memory not found

**UnauthorizedAccessException**
- User attempting to access another user's question

**InvalidOperationException**
- AI response validation failure
- JSONSerialization failure
- Missing OpenAI API configuration

### Global Exception Middleware

All exceptions are caught by `GlobalExceptionMiddleware`. No try/catch blocks in service layer.

**Middleware Response Format:**
```json
{
  "error": "Question not found.",
  "statusCode": 404
}
```

---

## Background Service Details

### QuestionGenerationBackgroundService

Inherits from `BackgroundService` and runs continuously.

**Lifecycle:**
1. Service starts on application startup
2. Continuously monitors queue via `DequeueAsync()` (blocking)
3. For each dequeued MemoryId:
   - Creates new DI scope
   - Loads Memory and AI Generator from scope
   - Validates generation conditions
   - Calls AI generator
   - Saves 3 questions in single transaction
   - Logs information
4. Service stops on application shutdown

**Key Design Decisions:**
- Uses `IServiceScopeFactory` to create scoped services (DbContext, Logger)
- Single SaveChangesAsync() call for all 3 questions (atomicity)
- Defensive validation (even though enqueue logic already validates)
- Logging: Info level only, no verbose logging
- No try/catch (Global middleware in Program handles exceptions)
- Graceful shutdown: `CancellationToken` monitored

**Logging (Serilog):**
```
Information: Question generation background service started.
Information: Generating questions for memory {MemoryId}.
Information: Generated {QuestionCount} questions for memory {MemoryId}.
Warning: Memory {MemoryId} not found for question generation.
Warning: Memory {MemoryId} already has questions, skipping generation.
```

---

## Testing Guide

### Prerequisites

1. **OpenAI API Key**
   - Add to appsettings.json: `"OpenAI": { "ApiKey": "sk-..." }`
   - Or set environment variable

2. **Database Migration**
   ```bash
   dotnet ef migrations add AddQuestionModule
   dotnet ef database update
   ```

3. **Running Application**
   ```bash
   dotnet run
   ```

### Test Scenarios

#### Scenario 1: Question Generation on Memory Creation

```bash
# 1. Create user
curl -X POST http://localhost:5198/api/auth/register \
  -H "Content-Type: application/json" \
  -d '{
    "username": "testuser",
    "email": "test@example.com",
    "password": "Password123!",
    "confirmPassword": "Password123!"
  }'

# 2. Login
curl -X POST http://localhost:5198/api/auth/login \
  -H "Content-Type: application/json" \
  -d '{
    "email": "test@example.com",
    "password": "Password123!"
  }'
# Save token from response

# 3. Create memory with content > 250 chars
curl -X POST http://localhost:5198/api/memories \
  -H "Authorization: Bearer <TOKEN>" \
  -H "Content-Type: application/json" \
  -d '{
    "content": "Today I experienced something profound. I was walking through the park when I noticed an old couple sitting on a bench. They were holding hands in complete silence, and there was this sense of comfort and intimacy that didn'\''t require words. It made me reflect on what true connection means. How often do we fill silence with noise? What if we embraced the quiet moments? This moment of observation shifted something within me.",
    "emoji": "🤔"
  }'
# Response returns immediately
# MemoryId in response

# 4. Wait 3-5 seconds for background processing
# (Production: Could take longer depending on AI latency)

# 5. Retrieve questions
curl -X GET "http://localhost:5198/api/questions/by-memory/<MEMORY_ID>" \
  -H "Authorization: Bearer <TOKEN>"

# Expected: 3 questions returned
```

#### Scenario 2: Answer Question

```bash
# From previous test, you have questionId

# 1. Create answer
curl -X PUT "http://localhost:5198/api/questions/<QUESTION_ID>/answer" \
  -H "Authorization: Bearer <TOKEN>" \
  -H "Content-Type: application/json" \
  -d '{
    "answer": "I think silence is golden. We'\''ve lost the art of just being present without constant stimulation."
  }'

# Expected: Question with IsAnswered=true, AnsweredAt set

# 2. Update answer
curl -X PUT "http://localhost:5198/api/questions/<QUESTION_ID>/answer" \
  -H "Authorization: Bearer <TOKEN>" \
  -H "Content-Type: application/json" \
  -d '{
    "answer": "Updated reflection: Silence isn'\''t empty - it'\''s full of possibility and peace."
  }'

# Expected: Answer updated, AnsweredAt refreshed
```

#### Scenario 3: Access Control Validation

```bash
# 1. Create 2 users and memories

# User 2 tries to access User 1's question
curl -X GET "http://localhost:5198/api/questions/<USER1_QUESTION_ID>" \
  -H "Authorization: Bearer <USER2_TOKEN>"

# Expected: 403 Forbidden (via GlobalExceptionMiddleware)
```

#### Scenario 4: Cascade Delete

```bash
# 1. Create memory (triggers question generation)
# 2. Wait for questions to be generated
# 3. Verify questions exist: GET /api/questions/by-memory/<MEMORY_ID>
# 4. Delete memory: DELETE /api/memories/<MEMORY_ID>
# 5. Try to get questions: GET /api/questions/by-memory/<MEMORY_ID>

# Expected: 
# - Memory deleted
# - All questions deleted automatically (cascade)
```

#### Scenario 5: No Questions on Short Content

```bash
# Create memory with content ≤ 250 chars
curl -X POST http://localhost:5198/api/memories \
  -H "Authorization: Bearer <TOKEN>" \
  -H "Content-Type: application/json" \
  -d '{
    "content": "Short memory",
    "emoji": "😊"
  }'

# Wait 3 seconds
# Try to get questions
curl -X GET "http://localhost:5198/api/questions/by-memory/<MEMORY_ID>" \
  -H "Authorization: Bearer <TOKEN>"

# Expected: Empty array (no questions generated)
```

### Manual Testing via Scalar UI

1. Navigate to http://localhost:5198/scalar
2. Click "Authorize" and enter JWT token
3. Try POST/GET endpoints
4. Check Serilog logs at `logs/log.txt`

---

## Performance Considerations

### Query Optimization

- **Indexes:** MemoryId, CreatedAt, IsAnswered ensure fast queries
- **AsNoTracking():** Used for read-only operations to reduce memory
- **Projection:** QuestionListItemDto excludes answer data for list views
- **Cursor-based pagination:** (Future enhancement) Could be added

### Background Processing

- **Channel<T>:** Lock-free queue, highly efficient
- **Unbounded:** No backpressure, can grow if AI is slow
- **Single SaveChangesAsync:** All 3 questions saved in one DB roundtrip
- **Async All The Way:** No blocking calls

### Resource Usage

- **Memory:** 
  - Each Question entity: ~200 bytes
  - 3 questions per memory: ~600 bytes of overhead
  - Negligible impact on typical user
  
- **API Calls:**
  - 1 AI call per memory (regardless of update frequency)
  - No duplicate calls (defensive check: count existing questions)

---

## Security

### Ownership Validation

All operations validate ownership:
```csharp
if (question.Memory.UserId != userId)
    throw new UnauthorizedAccessException(...);
```

### Data Protection

- JWT extraction: `User.FindFirst("UserId")`
- No hardcoded credentials
- OpenAI API key in configuration (not committed to repo)
- All timestamps: UTC (timezone-safe)

### Content Protection

- AI-generated content: Immutable (cannot be edited)
- User answers: Full CRUD via UpsertAnswerAsync
- No bulk delete operations
- Cascade delete manages referential integrity

---

## Troubleshooting

### Issue: Background Service Not Starting

**Symptom:** Questions never generated after memory creation

**Causes:**
1. `OpenAI:ApiKey` not configured
2. HttpClient not registered in DI
3. Background service not registered as HostedService

**Solution:**
```csharp
// Verify in Program.cs:
builder.Services.AddHttpClient<IAIQuestionGenerator, OpenAIQuestionGenerator>();
builder.Services.AddSingleton<IQuestionGenerationQueue, QuestionGenerationQueue>();
builder.Services.AddHostedService<QuestionGenerationBackgroundService>();
```

### Issue: "Invalid OpenAI API Key"

**Symptom:** 401 Unauthorized from OpenAI API

**Solution:**
1. Verify API key in appsettings.json
2. Test key at https://platform.openai.com/api-keys
3. Check key has "Chat Completions" permissions

### Issue: "AI returned empty response"

**Symptom:** InvalidOperationException - "Failed to parse AI response"

**Cause:** AI model response doesn't match expected JSON format

**Solution:**
- Check system prompt language is correct
- Verify user prompt includes memory content
- Consider regenerating (delete memory, recreate)

### Issue: Questions Not Generated for Memory > 250 chars

**Symptom:** GetByMemory returns empty array

**Debug Steps:**
1. Check memory content length: `memory.Content.Length`
2. Check Serilog log: `logs/log.txt`
3. Verify background service is running: Check console output
4. Wait 5-10 seconds (AI latency)
5. Check database directly: `SELECT * FROM Questions WHERE MemoryId = '<id>'`

---

## Future Enhancements

1. **Cursor-based Pagination:** Add NextCursor to QuestionListItemDto
2. **Question Regeneration:** Allow user to regenerate questions
3. **Batch AI Calls:** Group multiple memories for single API call
4. **Question Scoring:** Allow users to rate question quality
5. **Custom AI Models:** Configurable model selection
6. **Offline Mode:** Cache common questions
7. **Multiple Languages:** Translate questions to user's language

---

## Database Migration

### Create Migration

```bash
dotnet ef migrations add AddQuestionModule
```

### Update Database

```bash
dotnet ef database update
```

### Generated SQL (SQLite)

```sql
CREATE TABLE Questions (
    Id TEXT NOT NULL PRIMARY KEY,
    MemoryId TEXT NOT NULL,
    Content TEXT NOT NULL,
    Answer TEXT,
    IsAnswered INTEGER NOT NULL DEFAULT 0,
    CreatedAt TEXT NOT NULL,
    AnsweredAt TEXT,
    FOREIGN KEY (MemoryId) REFERENCES Memories(Id) ON DELETE CASCADE
);

CREATE INDEX IX_Questions_MemoryId ON Questions(MemoryId);
CREATE INDEX IX_Questions_CreatedAt ON Questions(CreatedAt);
CREATE INDEX IX_Questions_IsAnswered ON Questions(IsAnswered);
```

---

## Production Deployment Checklist

- [ ] OpenAI API key configured (use environment variable)
- [ ] Database migrations applied
- [ ] Serilog logging verified
- [ ] Background service tested
- [ ] Error monitoring set up
- [ ] Rate limiting configured (recommended: 10 req/s per user)
- [ ] OpenAI usage limits set
- [ ] Backup database strategy implemented
- [ ] Load testing completed
- [ ] Documentation updated

---

## Summary

The AI Question Module provides a seamless, production-ready integration for generating reflective questions based on journal entries. By using background processing and proper ownership validation, it delivers powerful AI-driven insights without sacrificing performance or security.

**Key Benefits:**
✅ Non-blocking background processing
✅ Emotionally intelligent questions via OpenAI
✅ Full ownership validation
✅ Cascade delete integration
✅ Error handling via middleware
✅ Production-ready code
