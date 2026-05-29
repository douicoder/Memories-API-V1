# Memory Module Documentation

## Overview
Production-ready Memory module for storing user memories with images using cursor-based pagination.

---

## Features

✅ **Create Memory** - Store memories with text and up to 3 images  
✅ **Update Memory** - Modify content, emoji, or images (owner only)  
✅ **Infinite Scroll** - Cursor-based pagination (latest → past)  
✅ **Get By ID** - Retrieve single memory with full image data  
✅ **Random Memory** - Get a random memory for user  
✅ **Filter By Emoji** - Find memories with specific emoji  
✅ **Date Range Filter** - Get memories within date range  
❌ **No Delete** - Memories cannot be deleted (intentional)

---

## Database Schema

### Memory Table
| Column | Type | Constraints | Notes |
|--------|------|-------------|-------|
| Id | GUID | PRIMARY KEY | Unique identifier |
| UserId | GUID | FOREIGN KEY | Reference to User |
| Content | TEXT | NOT NULL, 5000 max | Memory text |
| Emoji | TEXT | NOT NULL, 10 max | Emoji label |
| CreatedAt | DATETIME | NOT NULL | UTC creation time |
| UpdatedAt | DATETIME | NULLABLE | UTC update time |

**Indexes:**
- UserId - for filtering by user
- CreatedAt - for chronological ordering
- Emoji - for emoji filtering

### MemoryImage Table
| Column | Type | Constraints | Notes |
|--------|------|-------------|-------|
| Id | GUID | PRIMARY KEY | Unique identifier |
| MemoryId | GUID | FOREIGN KEY | Reference to Memory |
| ImageData | BLOB | NOT NULL | Binary image data |
| ContentType | TEXT | NOT NULL, 50 max | MIME type |

**Cascade Delete:** Deleting a Memory automatically deletes all associated images.

---

## API Endpoints

### 1. Create Memory

**Request:**
```http
POST /api/memory
Authorization: Bearer <jwt-token>
Content-Type: multipart/form-data

FormData:
- Content: "Had a wonderful day at the beach!" (required)
- Emoji: "🏖️" (required)
- Images: [file1.jpg, file2.png] (optional, max 3)
```

**Response:** 201 Created
```json
{
  "id": "b5a7c8e1-2f3a-4d5b-8c9e-1a2f3c4d5e6f",
  "content": "Had a wonderful day at the beach!",
  "emoji": "🏖️",
  "createdAt": "2026-03-01T12:00:00Z",
  "updatedAt": null,
  "images": [
    {
      "id": "a1b2c3d4-e5f6-7890-1234-567890abcdef",
      "contentType": "image/jpeg",
      "imageDataBase64": "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mNk+M9QDwADhgGAWjR9awAAAABJRU5ErkJggg=="
    }
  ]
}
```

**Validation:**
- Content: Required, 1-5000 characters
- Emoji: Required, 1-10 characters
- Images: Optional, max 3, each ≤5MB, JPEG/PNG only
- Must be authenticated

---

### 2. Update Memory

**Request:**
```http
PUT /api/memory/{id}
Authorization: Bearer <jwt-token>
Content-Type: multipart/form-data

FormData:
- Content: "Updated text" (optional)
- Emoji: "🎉" (optional)
- Images: [file1.jpg] (optional, replaces all if provided)
```

**Response:** 200 OK
```json
{
  "id": "b5a7c8e1-2f3a-4d5b-8c9e-1a2f3c4d5e6f",
  "content": "Updated text",
  "emoji": "🎉",
  "createdAt": "2026-03-01T12:00:00Z",
  "updatedAt": "2026-03-01T13:30:00Z",
  "images": [...]
}
```

**Requirements:**
- Must be owner of memory
- At least one field must be provided (Content/Emoji/Images)
- If new images provided, replaces all existing images
- UpdatedAt is set automatically

---

### 3. Get Memories (Infinite Scroll)

**Request:**
```http
GET /api/memory?pageSize=10&cursor=2026-03-01T12:00:00Z
Authorization: Bearer <jwt-token>
```

**Query Parameters:**
- `pageSize` (optional, default: 10, max: 50)
- `cursor` (optional DateTime, ISO 8601 format)

**Response:** 200 OK
```json
{
  "items": [
    {
      "id": "b5a7c8e1-2f3a-4d5b-8c9e-1a2f3c4d5e6f",
      "content": "Had a wonderful day at the beach!",
      "emoji": "🏖️",
      "createdAt": "2026-03-01T12:00:00Z",
      "updatedAt": null,
      "imageCount": 2
    },
    {
      "id": "a2b3c4d5-e6f7-8901-2345-678901bcdefg",
      "content": "Morning coffee time",
      "emoji": "☕",
      "createdAt": "2026-02-28T08:30:00Z",
      "updatedAt": null,
      "imageCount": 1
    }
  ],
  "nextCursor": "2026-02-28T08:30:00Z",
  "hasMore": true
}
```

**Cursor Logic:**
- First request: omit cursor → gets latest `pageSize` memories
- Next page: use `nextCursor` from previous response
- Memories before cursor time are returned
- Results ordered: latest to oldest

**Important:** Images are NOT included (use GET /api/memory/{id} to get full details)

---

### 4. Get Memory By ID

**Request:**
```http
GET /api/memory/{id}
Authorization: Bearer <jwt-token>
```

**Response:** 200 OK
```json
{
  "id": "b5a7c8e1-2f3a-4d5b-8c9e-1a2f3c4d5e6f",
  "content": "Had a wonderful day at the beach!",
  "emoji": "🏖️",
  "createdAt": "2026-03-01T12:00:00Z",
  "updatedAt": null,
  "images": [
    {
      "id": "a1b2c3d4-e5f6-7890-1234-567890abcdef",
      "contentType": "image/jpeg",
      "imageDataBase64": "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mNk+M9QDwADhgGAWjR9awAAAABJRU5ErkJggg=="
    }
  ]
}
```

**Requirements:**
- Must be owner to view
- Full image data included (base64 encoded)

---

### 5. Get Random Memory

**Request:**
```http
GET /api/memory/random
Authorization: Bearer <jwt-token>
```

**Response:** 200 OK
```json
{
  "id": "b5a7c8e1-2f3a-4d5b-8c9e-1a2f3c4d5e6f",
  "content": "Had a wonderful day at the beach!",
  "emoji": "🏖️",
  "createdAt": "2026-03-01T12:00:00Z",
  "updatedAt": null,
  "imageCount": 2
}
```

**Notes:**
- Images not included (list format)
- Returns 404 if no memories exist
- Random selection from user's memories

---

### 6. Get Memories By Emoji

**Request:**
```http
GET /api/memory/by-emoji/🏖️
Authorization: Bearer <jwt-token>
```

**Response:** 200 OK
```json
[
  {
    "id": "b5a7c8e1-2f3a-4d5b-8c9e-1a2f3c4d5e6f",
    "content": "Had a wonderful day at the beach!",
    "emoji": "🏖️",
    "createdAt": "2026-03-01T12:00:00Z",
    "updatedAt": null,
    "imageCount": 2
  },
  {
    "id": "c6d7e8f9-0a1b-2c3d-4e5f-6a7b8c9d0e1f",
    "content": "Beach day again!",
    "emoji": "🏖️",
    "createdAt": "2026-02-25T14:15:00Z",
    "updatedAt": null,
    "imageCount": 0
  }
]
```

**Notes:**
- Ordered by CreatedAt (newest first)
- Emoji parameter is URL-encoded
- Images not included

---

### 7. Get Memories By Date Range

**Request:**
```http
GET /api/memory/by-date-range?startDate=2026-03-01&endDate=2026-03-05
Authorization: Bearer <jwt-token>
```

**Query Parameters:**
- `startDate` (required, ISO date format YYYY-MM-DD)
- `endDate` (required, ISO date format YYYY-MM-DD)

**Response:** 200 OK
```json
[
  {
    "id": "b5a7c8e1-2f3a-4d5b-8c9e-1a2f3c4d5e6f",
    "content": "Had a wonderful day at the beach!",
    "emoji": "🏖️",
    "createdAt": "2026-03-01T12:00:00Z",
    "updatedAt": null,
    "imageCount": 2
  }
]
```

**Behavior:**
- Inclusive on both dates
- Time portion ignored (full day included)
- Ordered by CreatedAt (newest first)
- Only returns user's memories

---

## Error Handling

All errors use global exception middleware. Response format:

```json
{
  "error": "Error message",
  "timestamp": "2026-03-01T12:00:00Z"
}
```

### Common Errors

| Status | Error | When |
|--------|-------|------|
| 400 | "Content must be between 1 and 5000 characters" | Invalid content |
| 400 | "Maximum 3 images allowed per memory" | Too many images |
| 400 | "Image size cannot exceed 5MB" | Image too large |
| 400 | "Only JPEG and PNG images are allowed" | Invalid image type |
| 401 | "You can only update your own memories" | Not owner of memory |
| 401 | "You can only view your own memories" | Accessing another user's memory |
| 404 | "Memory not found" | Memory ID doesn't exist |
| 500 | "An unexpected error occurred" | Server error |

---

## Setup Instructions

### 1. Create Migration

```powershell
dotnet ef migrations add AddMemoryModule
```

### 2. Apply Migration

```powershell
dotnet ef database update
```

### 3. Build Project

```powershell
dotnet build
```

### 4. Run API

```powershell
dotnet run
```

---

## Testing

### Test Create Memory

```bash
curl -X POST http://localhost:5198/api/memory \
  -H "Authorization: Bearer <token>" \
  -F "Content=Had a great day!" \
  -F "Emoji=😊" \
  -F "Images=@image1.jpg;type=image/jpeg" \
  -F "Images=@image2.png;type=image/png"
```

### Test Infinite Scroll

```bash
# First page (latest)
curl "http://localhost:5198/api/memory?pageSize=10" \
  -H "Authorization: Bearer <token>"

# Next page (using cursor)
curl "http://localhost:5198/api/memory?pageSize=10&cursor=2026-03-01T12:00:00Z" \
  -H "Authorization: Bearer <token>"
```

### Test Date Range Filter

```bash
curl "http://localhost:5198/api/memory/by-date-range?startDate=2026-03-01&endDate=2026-03-05" \
  -H "Authorization: Bearer <token>"
```

---

## Performance Considerations

✅ **Cursor-based pagination** - Efficient infinite scroll  
✅ **Proper indexes** - UserId, CreatedAt, Emoji  
✅ **No N+1 queries** - Single projections for lists  
✅ **Image data excluded from lists** - Reduces payload  
✅ **Async/await throughout** - Non-blocking operations  
✅ **Cascade deletes configured** - Data integrity

---

## Database Switching

To switch databases, only change the DbContext configuration in Program.cs:

**SQLite (current):**
```csharp
options.UseSqlite(connectionString)
```

**SQL Server:**
```csharp
options.UseSqlServer(connectionString)
```

**PostgreSQL:**
```csharp
options.UseNpgsql(connectionString)
```

All service logic remains unchanged.

---

## Security Notes

✅ All endpoints require JWT authentication  
✅ Ownership validation on every operation  
✅ Image content type validation  
✅ Image size limits enforced  
✅ No SQL injection (EF Core parameterized)  
✅ No mass assignment vulnerability (DTOs)  
✅ Global exception middleware prevents info leakage

---

## Architecture

Clean Architecture principles followed:

```
Controllers
    └─> Services (IMemoryService)
        └─> Data (AppDbContext)
```

- No business logic in controllers
- Service layer handles all logic
- DTOs for data transfer
- Domains for entity models
- Global exception handling
- Dependency injection

