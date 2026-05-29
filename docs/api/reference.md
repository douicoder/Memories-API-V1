# WebApplication1 API Documentation

**Version:** 1.0  
**Base URL:** `https://localhost:7001`  
**API Prefix:** `/api`

---

## Table of Contents

1. [Quick Start](#quick-start)
2. [Authentication](#authentication)
3. [Letters API](#letters-api)
4. [Memory API](#memory-api)
5. [Questions API](#questions-api)
6. [Error Handling](#error-handling)
7. [Configuration](#configuration)

---

## Quick Start

### Get Your First Token

```bash
# 1. Register a new user
curl -X POST https://localhost:7001/api/auth/register \
  -H "Content-Type: application/json" \
  -d '{"username":"testuser","email":"test@example.com","password":"Password123!","confirmPassword":"Password123!"}'

# Response includes token:
# {"token": "eyJhbGciOi...", "username": "testuser", ...}

# 2. Use the token for authenticated requests
curl https://localhost:7001/api/letters \
  -H "Authorization: Bearer eyJhbGciOi..."
```

### All Endpoints Summary

| Module | Method | Endpoint | Auth | Description |
|--------|--------|----------|------|-------------|
| **Auth** | POST | `/api/auth/register` | No | Register user |
| | POST | `/api/auth/login` | No | Login |
| | POST | `/api/auth/verify-email` | No | Verify email with OTP |
| | POST | `/api/auth/resend-verification-code` | No | Resend email verification OTP |
| | POST | `/api/auth/request-password-reset` | No | Request password reset OTP |
| | POST | `/api/auth/reset-password` | No | Reset password using OTP |
| | POST | `/api/auth/change-password` | Yes | Change password |
| | DELETE | `/api/auth/delete-all-users` | No | Delete all (dev) |
| **Letters** | POST | `/api/letters` | Yes | Create letter |
| | PUT | `/api/letters/{id}` | Yes | Update letter |
| | GET | `/api/letters` | Yes | List letters |
| | GET | `/api/letters/{id}` | Yes | Get letter |
| | GET | `/api/letters/by-status/{status}` | Yes | Filter by status |
| **Memory** | POST | `/api/memory` | Yes | Create memory |
| | PUT | `/api/memory/{id}` | Yes | Update memory |
| | GET | `/api/memory` | Yes | List memories |
| | GET | `/api/memory/{id}` | Yes | Get memory |
| | GET | `/api/memory/random` | Yes | Random memory |
| | GET | `/api/memory/by-emoji/{emoji}` | Yes | Filter by emoji |
| | GET | `/api/memory/by-date-range` | Yes | Filter by date |
| **Questions** | GET | `/api/questions/by-memory/{id}` | Yes | Get questions |
| | GET | `/api/questions/{id}` | Yes | Get question |
| | PUT | `/api/questions/{id}/answer` | Yes | Answer question |

---

## Common Headers

| Header | Value | Required | Description |
|--------|-------|----------|-------------|
| `Authorization` | `Bearer <token>` | Yes* | JWT token for auth |
| `Content-Type` | `application/json` | For JSON | JSON request body |
| `Content-Type` | `multipart/form-data` | For uploads | File uploads |

*Required for all endpoints except `/api/auth/register`, `/api/auth/login`, `/api/auth/verify-email`, `/api/auth/resend-verification-code`, `/api/auth/request-password-reset`, `/api/auth/reset-password`

---

## Common HTTP Status Codes

| Code | Meaning | When |
|------|---------|------|
| 200 | OK | Request succeeded |
| 201 | Created | Resource created |
| 204 | No Content | Success, no body |
| 400 | Bad Request | Validation failed |
| 401 | Unauthorized | Missing/invalid token |
| 403 | Forbidden | Valid token, no access |
| 404 | Not Found | Resource doesn't exist |
| 500 | Server Error | Unexpected error |

---

## Authentication

### POST /api/auth/register

Create a new user account and send a 6-digit email verification OTP (expires in 5 minutes).

**Request:**
```json
{
  "username": "johndoe",
  "email": "john@example.com",
  "password": "SecurePassword123!",
  "confirmPassword": "SecurePassword123!"
}
```

**Response (201):**
```json
{
  "token": "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...",
  "username": "johndoe",
  "email": "john@example.com",
  "expiresAt": "2026-03-28T10:30:45.123Z"
}
```

| Field | Type | Description |
|-------|------|-------------|
| `token` | string | JWT token (use in Authorization header) |
| `username` | string | User's username |
| `email` | string | User's email |
| `expiresAt` | datetime | Token expiration timestamp |

**Validation:**
- `username`: 3-100 characters, unique
- `email`: Valid format, unique
- `password`: Minimum 8 characters
- `confirmPassword`: Must match password

---

### POST /api/auth/login

Authenticate and get JWT token.

If the account is not verified, login is blocked, a new verification OTP is sent, and the API returns:
- `400 Bad Request`
- Message: `Email not verified. Verification code sent.`

**Request:**
```json
{
  "email": "john@example.com",
  "password": "SecurePassword123!"
}
```

**Response (200):**
```json
{
  "token": "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...",
  "username": "johndoe",
  "email": "john@example.com",
  "expiresAt": "2026-03-28T10:30:45.123Z"
}
```

---

### POST /api/auth/change-password

Change password for authenticated user.

**Headers:** `Authorization: Bearer <token>`

**Request:**
```json
{
  "currentPassword": "OldPassword123!",
  "newPassword": "NewPassword456!",
  "confirmPassword": "NewPassword456!"
}
```

**Response:** `204 No Content`

---

### POST /api/auth/verify-email

Verify email using OTP.

**Request:**
```json
{
  "email": "john@example.com",
  "code": "123456"
}
```

**Response (200):**
```json
"Email verified successfully"
```

---

### POST /api/auth/resend-verification-code

Resend a fresh email verification OTP (expires in 5 minutes).

**Request:**
```json
{
  "email": "john@example.com"
}
```

**Response:** `204 No Content`

---

### POST /api/auth/request-password-reset

Request a password reset OTP (expires in 5 minutes).

**Request:**
```json
{
  "email": "john@example.com"
}
```

**Response:** `204 No Content`

---

### POST /api/auth/reset-password

Reset password using OTP.

**Request:**
```json
{
  "email": "john@example.com",
  "code": "123456",
  "newPassword": "ResetPassword789!"
}
```

**Response:** `204 No Content`

---

### DELETE /api/auth/delete-all-users

Delete all users (development only).

**Response:** `204 No Content`

---

## Letters API

Time-locked letters that reveal content only after unlock date.

### Offline Sync

Letters support offline sync with idempotent operations:

| Field | Type | Description |
|-------|------|-------------|
| `clientGeneratedId` | GUID | Client-generated, prevents duplicates |
| `userCreatedAt` | DateTime | Client's creation time (preserved) |
| `serverCreatedAt` | DateTime | Server processing time (for ordering) |

**Idempotent Create:** Same `clientGeneratedId` + `userId` returns existing letter.

---

### POST /api/letters

Create a time-locked letter.

**Headers:** `Authorization: Bearer <token>`

**Request:**
```json
{
  "clientGeneratedId": "b5a7c8e1-2f3a-4d5b-8c9e-1a2f3c4d5e6f",
  "title": "Letter to my future self",
  "content": "Remember to pursue your dreams...",
  "createdAt": "2026-03-01T12:00:00Z",
  "unlockDate": "2026-12-31T23:59:59Z"
}
```

**Response (201):**
```json
{
  "id": "b5a7c8e1-2f3a-4d5b-8c9e-1a2f3c4d5e6f",
  "clientGeneratedId": "b5a7c8e1-2f3a-4d5b-8c9e-1a2f3c4d5e6f",
  "title": "Letter to my future self",
  "content": "Remember to pursue your dreams...",
  "userCreatedAt": "2026-03-01T12:00:00Z",
  "serverCreatedAt": "2026-03-01T12:00:05Z",
  "unlockDate": "2026-12-31T23:59:59Z",
  "updatedAt": null,
  "isOpened": false,
  "openedAt": null,
  "isLocked": true
}
```

| Field | Type | Description |
|-------|------|-------------|
| `id` | GUID | Server-assigned ID |
| `clientGeneratedId` | GUID | Client's ID (for sync) |
| `title` | string | Letter title |
| `content` | string | Letter content |
| `userCreatedAt` | DateTime | Client timestamp |
| `serverCreatedAt` | DateTime | Server timestamp |
| `unlockDate` | DateTime | When letter unlocks |
| `updatedAt` | DateTime? | Last update time |
| `isOpened` | bool | Has been viewed |
| `openedAt` | DateTime? | First view time |
| `isLocked` | bool | Still locked? |

**Validation:**
- `clientGeneratedId`: Required, GUID
- `title`: 1-500 characters
- `content`: 1-10000 characters
- `createdAt`: Required, DateTime
- `unlockDate`: Must be in the future

---

### PUT /api/letters/{id}

Update letter (before unlock).

**Headers:** `Authorization: Bearer <token>`

**Request:**
```json
{
  "title": "Updated title",
  "content": "Updated content"
}
```

**Response (200):**
```json
{
  "id": "b5a7c8e1-2f3a-4d5b-8c9e-1a2f3c4d5e6f",
  "clientGeneratedId": "b5a7c8e1-2f3a-4d5b-8c9e-1a2f3c4d5e6f",
  "title": "Updated title",
  "content": "Updated content",
  "userCreatedAt": "2026-03-01T12:00:00Z",
  "serverCreatedAt": "2026-03-01T12:00:05Z",
  "unlockDate": "2026-12-31T23:59:59Z",
  "updatedAt": "2026-03-01T13:30:00Z",
  "isOpened": false,
  "openedAt": null,
  "isLocked": true
}
```

**Notes:**
- Cannot update after `unlockDate`
- Cannot modify `clientGeneratedId`, `createdAt`, or `unlockDate`

---

### GET /api/letters

List letters with pagination.

**Headers:** `Authorization: Bearer <token>`

**Query Parameters:**
| Param | Type | Default | Description |
|-------|------|---------|-------------|
| `pageSize` | int | 10 | Items per page (max 50) |
| `cursor` | DateTime | null | Pagination cursor |

**Response (200):**
```json
{
  "items": [
    {
      "id": "b5a7c8e1-2f3a-4d5b-8c9e-1a2f3c4d5e6f",
      "clientGeneratedId": "b5a7c8e1-2f3a-4d5b-8c9e-1a2f3c4d5e6f",
      "title": "Letter to my future self",
      "userCreatedAt": "2026-03-01T12:00:00Z",
      "serverCreatedAt": "2026-03-01T12:00:05Z",
      "unlockDate": "2026-12-31T23:59:59Z",
      "isLocked": true,
      "isOpened": false
    }
  ],
  "nextCursor": "2026-02-28T08:30:00Z",
  "hasMore": true
}
```

| Field | Type | Description |
|-------|------|-------------|
| `items` | array | List of letters |
| `nextCursor` | DateTime? | Next page cursor |
| `hasMore` | bool | More pages available |

---

### GET /api/letters/{id}

Get single letter.

**Headers:** `Authorization: Bearer <token>`

**Response - Locked (200):**
```json
{
  "id": "b5a7c8e1-2f3a-4d5b-8c9e-1a2f3c4d5e6f",
  "clientGeneratedId": "b5a7c8e1-2f3a-4d5b-8c9e-1a2f3c4d5e6f",
  "title": "Letter to my future self",
  "content": null,
  "userCreatedAt": "2026-03-01T12:00:00Z",
  "serverCreatedAt": "2026-03-01T12:00:05Z",
  "unlockDate": "2026-12-31T23:59:59Z",
  "updatedAt": null,
  "isOpened": false,
  "openedAt": null,
  "isLocked": true
}
```

**Response - Unlocked (200):**
```json
{
  "id": "b5a7c8e1-2f3a-4d5b-8c9e-1a2f3c4d5e6f",
  "clientGeneratedId": "b5a7c8e1-2f3a-4d5b-8c9e-1a2f3c4d5e6f",
  "title": "Happy Birthday Letter",
  "content": "Happy Birthday to you!",
  "userCreatedAt": "2026-02-28T08:00:00Z",
  "serverCreatedAt": "2026-02-28T08:30:00Z",
  "unlockDate": "2026-03-01T00:00:00Z",
  "updatedAt": null,
  "isOpened": true,
  "openedAt": "2026-03-01T12:30:00Z",
  "isLocked": false
}
```

**Lock Behavior:**
- **Locked:** `content: null`, `isLocked: true`
- **Unlocked (first view):** Returns content, sets `isOpened: true`, `openedAt` = now
- **Unlocked (subsequent):** Returns content, no changes

---

### GET /api/letters/by-status/{status}

Filter letters by lock status.

**Headers:** `Authorization: Bearer <token>`

**Path:** `locked` or `unlocked`

**Response (200):**
```json
[
  {
    "id": "b5a7c8e1-2f3a-4d5b-8c9e-1a2f3c4d5e6f",
    "clientGeneratedId": "b5a7c8e1-2f3a-4d5b-8c9e-1a2f3c4d5e6f",
    "title": "Letter to my future self",
    "userCreatedAt": "2026-03-01T12:00:00Z",
    "serverCreatedAt": "2026-03-01T12:00:05Z",
    "unlockDate": "2026-12-31T23:59:59Z",
    "isLocked": true,
    "isOpened": false
  }
]
```

---

## Memory API

Journal entries with images and emoji categorization.

### Offline Sync

Same pattern as Letters:
- `clientGeneratedId` - for idempotent creates
- `userCreatedAt` - preserves client time
- `serverCreatedAt` - server processing time

---

### POST /api/memory

Create memory with optional images.

**Headers:** `Authorization: Bearer <token>`, `Content-Type: multipart/form-data`

**Form Data:**
| Field | Type | Required | Description |
|-------|------|---------|-------------|
| `ClientGeneratedId` | GUID | Yes | Sync ID |
| `Title` | string | Yes | Max 120 chars |
| `Content` | string | Yes | 1-5000 chars |
| `Emoji` | string | Yes | 1-10 chars |
| `CreatedAt` | DateTime | Yes | Client timestamp |
| `Images` | File[] | No | Max 3, JPEG/PNG, 5MB each |
| `GenerateQuestions` | bool | No | If `false`, no AI questions will be generated (default `true`) |

**Response (201):**
```json
{
  "id": "b5a7c8e1-2f3a-4d5b-8c9e-1a2f3c4d5e6f",
  "clientGeneratedId": "b5a7c8e1-2f3a-4d5b-8c9e-1a2f3c4d5e6f",
  "title": "Beach Day",
  "content": "Had a wonderful day at the beach!",
  "emoji": "🏖️",
  "userCreatedAt": "2026-03-01T12:00:00Z",
  "serverCreatedAt": "2026-03-01T12:00:00Z",
  "updatedAt": null,
  "images": [
    {
      "id": "a1b2c3d4-e5f6-7890-1234-567890abcdef",
      "imageDataBase64": "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mNk..."
    }
  ]
}
```

**Note:** If `GenerateQuestions` is `true` and content length > 75 chars, the memory is enqueued for AI question generation via Gemini.

---

### PUT /api/memory/{id}

Update memory.

**Headers:** `Authorization: Bearer <token>`, `Content-Type: multipart/form-data`

**Form Data:**
| Field | Type | Required | Description |
|-------|------|---------|-------------|
| `Content` | string | No | 1-5000 chars |
| `Emoji` | string | No | 1-10 chars |
| `Images` | File[] | No | Replaces all images |

**Response (200):**
```json
{
  "id": "b5a7c8e1-2f3a-4d5b-8c9e-1a2f3c4d5e6f",
  "clientGeneratedId": "b5a7c8e1-2f3a-4d5b-8c9e-1a2f3c4d5e6f",
  "title": "Beach Day",
  "content": "Updated content",
  "emoji": "🎉",
  "userCreatedAt": "2026-03-01T12:00:00Z",
  "serverCreatedAt": "2026-03-01T12:00:00Z",
  "updatedAt": "2026-03-01T13:30:00Z",
  "images": []
}
```

---

### GET /api/memory

List memories with pagination.

**Headers:** `Authorization: Bearer <token>`

**Query Parameters:** `pageSize` (default 10), `cursor`

**Response (200):**
```json
{
  "items": [
    {
      "id": "b5a7c8e1-2f3a-4d5b-8c9e-1a2f3c4d5e6f",
      "clientGeneratedId": "b5a7c8e1-2f3a-4d5b-8c9e-1a2f3c4d5e6f",
      "title": "Beach Day",
      "content": "Had a wonderful day at the beach!",
      "emoji": "🏖️",
      "userCreatedAt": "2026-03-01T12:00:00Z",
      "serverCreatedAt": "2026-03-01T12:00:00Z",
      "updatedAt": null,
      "imageCount": 2
    }
  ],
  "nextCursor": "2026-02-28T08:30:00Z",
  "hasMore": true
}
```

---

### GET /api/memory/{id}

Get memory with full image data.

**Headers:** `Authorization: Bearer <token>`

**Response (200):**
```json
{
  "id": "b5a7c8e1-2f3a-4d5b-8c9e-1a2f3c4d5e6f",
  "clientGeneratedId": "b5a7c8e1-2f3a-4d5b-8c9e-1a2f3c4d5e6f",
  "title": "Beach Day",
  "content": "Had a wonderful day at the beach!",
  "emoji": "🏖️",
  "userCreatedAt": "2026-03-01T12:00:00Z",
  "serverCreatedAt": "2026-03-01T12:00:00Z",
  "updatedAt": null,
  "images": [
    {
      "id": "a1b2c3d4-e5f6-7890-1234-567890abcdef",
      "imageDataBase64": "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mNk..."
    }
  ]
}
```

---

### GET /api/memory/random

Get random memory.

**Headers:** `Authorization: Bearer <token>`

**Response (200):**
```json
{
  "id": "b5a7c8e1-2f3a-4d5b-8c9e-1a2f3c4d5e6f",
  "clientGeneratedId": "b5a7c8e1-2f3a-4d5b-8c9e-1a2f3c4d5e6f",
  "title": "Beach Day",
  "content": "Had a wonderful day at the beach!",
  "emoji": "🏖️",
  "userCreatedAt": "2026-03-01T12:00:00Z",
  "serverCreatedAt": "2026-03-01T12:00:00Z",
  "updatedAt": null,
  "imageCount": 2
}
```

---

### GET /api/memory/by-emoji/{emoji}

Filter memories by emoji.

**Headers:** `Authorization: Bearer <token>`

**Path:** URL-encoded emoji (e.g., `%F0%9F%8C%96%EF%B8%8F` for 🏖️)

**Response (200):** Array of memory list items

---

### GET /api/memory/by-date-range

Filter memories by date range.

**Headers:** `Authorization: Bearer <token>`

**Query Parameters:**
| Param | Type | Required | Description |
|-------|------|---------|-------------|
| `startDate` | Date | Yes | YYYY-MM-DD |
| `endDate` | Date | Yes | YYYY-MM-DD |

**Example:** `/api/memory/by-date-range?startDate=2026-03-01&endDate=2026-03-05`

**Response (200):** Array of memory list items

---

## Questions API

AI-generated reflective questions from memories.

Questions are automatically created when memories have content > 250 characters.

---

### GET /api/questions/by-memory/{memoryId}

Get all questions for a memory.

**Headers:** `Authorization: Bearer <token>`

**Response (200):**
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
    "content": "How did this moment change your perspective?",
    "isAnswered": true,
    "createdAt": "2026-03-01T10:30:45Z"
  }
]
```

| Field | Type | Description |
|-------|------|-------------|
| `id` | GUID | Question ID |
| `memoryId` | GUID | Parent memory |
| `content` | string | Question text |
| `isAnswered` | bool | Has answer? |
| `createdAt` | DateTime | When created |

---

### GET /api/questions/{questionId}

Get question with full answer.

**Headers:** `Authorization: Bearer <token>`

**Response (200):**
```json
{
  "id": "550e8400-e29b-41d4-a716-446655440000",
  "memoryId": "550e8400-e29b-41d4-a716-446655440001",
  "content": "What specific moment stood out most to you?",
  "answer": "When I realized I wasn't alone",
  "isAnswered": true,
  "createdAt": "2026-03-01T10:30:45Z",
  "answeredAt": "2026-03-01T11:45:00Z"
}
```

| Field | Type | Description |
|-------|------|-------------|
| `answer` | string? | User's answer |
| `answeredAt` | DateTime? | When answered |

---

### PUT /api/questions/{questionId}/answer

Create or update answer.

**Headers:** `Authorization: Bearer <token>`

**Request:**
```json
{
  "answer": "My reflective response to this question"
}
```

**Response (200):**
```json
{
  "id": "550e8400-e29b-41d4-a716-446655440000",
  "memoryId": "550e8400-e29b-41d4-a716-446655440001",
  "content": "What specific moment stood out most to you?",
  "answer": "My reflective response to this question",
  "isAnswered": true,
  "createdAt": "2026-03-01T10:30:45Z",
  "answeredAt": "2026-03-01T12:00:00Z"
}
```

**Upsert Behavior:**
- **First call:** Creates answer, sets `isAnswered: true`, `answeredAt: now`
- **Subsequent calls:** Updates answer, refreshes `answeredAt`

---

## Error Handling

All errors return JSON:

```json
{
  "error": "Error message describing what went wrong",
  "timestamp": "2026-03-01T12:00:00Z"
}
```

### Error Codes

| Status | Message | Cause |
|--------|---------|-------|
| 400 | UnlockDate must be in the future | Letter unlock date is past |
| 400 | Cannot update a letter after its unlock date | Letter already unlocked |
| 400 | Status must be 'locked' or 'unlocked' | Invalid status param |
| 400 | Content must be between 1 and 5000 characters | Invalid content length |
| 400 | Maximum 3 images allowed per memory | Too many images |
| 400 | Image size cannot exceed 5MB | Image too large |
| 400 | Only JPEG and PNG images are allowed | Wrong image type |
| 400 | Passwords do not match | Confirm password mismatch |
| 400 | Invalid email format | Bad email format |
| 400 | Email not verified. Verification code sent. | Login blocked until verified |
| 400 | Invalid verification code. | Wrong OTP or not latest OTP |
| 400 | Verification code has expired. | OTP older than 5 minutes |
| 400 | Email is already verified. | Resend requested for verified account |
| 401 | Unauthorized access. | No/missing token |
| 401 | Invalid email or password | Wrong credentials |
| 401 | Current password is incorrect | Wrong current password |
| 401 | You can only update your own letters | Not letter owner |
| 401 | You can only view your own letters | Not letter owner |
| 401 | You can only update your own memories | Not memory owner |
| 401 | You can only view your own memories | Not memory owner |
| 404 | Resource not found. | Generic not found |
| 404 | Memory not found | Memory doesn't exist |
| 404 | Letter not found | Letter doesn't exist |
| 404 | Question not found | Question doesn't exist |
| 404 | User with this email not found | Email not registered |
| 404 | No memories found | No memories for user |
| 500 | An unexpected error occurred. | Server error |

---

## Configuration

### appsettings.json

```json
{
  "Logging": {
    "LogLevel": {
      "Default": "Information",
      "Microsoft.AspNetCore": "Warning",
      "Microsoft.EntityFrameworkCore": "Information"
    }
  },
  "AllowedHosts": "*",
  "ConnectionStrings": {
    "DefaultConnection": "Data Source=Data\\app.db;"
  },
  "Jwt": {
    "Key": "your-super-secret-key-min-32-chars-long-here!!!",
    "Issuer": "WebApplication1",
    "Audience": "WebApplication1Users",
    "ExpirationMinutes": 10080
  },
  "Smtp": {
    "Host": "smtp.gmail.com",
    "Port": "587",
    "Username": "your-email@gmail.com",
    "Password": "your-app-password",
    "FromEmail": "your-email@gmail.com"
  },
  "Serilog": {
    "MinimumLevel": "Information"
  },
  "Gemini": {
    "ApiKey": "your-gemini-api-key",
    "Model": "gemini-2.5-flash-lite"
  }
}
```

### Settings Reference

| Setting | Description | Default |
|---------|-------------|---------|
| `ConnectionStrings:DefaultConnection` | SQLite path | `Data Source=Data\app.db;` |
| `Jwt:Key` | Signing key (32+ chars) | Required |
| `Jwt:Issuer` | Token issuer | WebApplication1 |
| `Jwt:Audience` | Token audience | WebApplication1Users |
| `Jwt:ExpirationMinutes` | Token lifetime | 10080 (7 days) |
| `Smtp:Host` | SMTP server host | smtp.gmail.com |
| `Smtp:Port` | SMTP server port | 587 |
| `Smtp:Username` | SMTP username | Required |
| `Smtp:Password` | SMTP app password | Required |
| `Smtp:FromEmail` | Sender email address | Required |
| `Gemini:ApiKey` | Gemini API key | Required |
| `Gemini:Model` | Gemini model | gemini-2.5-flash-lite |

### Database Switching

```csharp
// SQLite (default)
options.UseSqlite(connectionString);

// SQL Server
options.UseSqlServer(connectionString);

// PostgreSQL
options.UseNpgsql(connectionString);
```

---

## Running the API

```powershell
# Build
dotnet build

# Apply migrations
dotnet ef database update

# Run
dotnet run
```

**URLs:**
- HTTPS: `https://localhost:7001`
- HTTP: `http://localhost:5000`
- Scalar UI: `https://localhost:7001/scalar`

---

## JWT Token

### Token Structure

```json
{
  "UserId": "b5a7c8e1-2f3a-4d5b-8c9e-1a2f3c4d5e6f",
  "email": "john@example.com",
  "name": "johndoe",
  "exp": 1741521045
}
```

### Using the Token

```http
Authorization: Bearer eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...
```

### Expiration
- Tokens expire after 7 days (10080 minutes)
- Expired tokens return 401 Unauthorized

---

## Pagination

All list endpoints use cursor-based pagination.

### Request
```
GET /api/letters?pageSize=10&cursor=2026-03-01T12:00:00Z
```

### Response
```json
{
  "items": [...],
  "nextCursor": "2026-02-28T08:30:00Z",
  "hasMore": true
}
```

### How It Works
1. Request `pageSize + 1` items
2. If > pageSize, set `hasMore: true`
3. Return `pageSize` items
4. Use last item's `serverCreatedAt` as `nextCursor`
5. Pass `nextCursor` for next page

### Cursor Fields
- **Letters:** `serverCreatedAt`
- **Memories:** `serverCreatedAt`
