# API Testing Guide

## Overview
This guide covers how to test all authentication endpoints in the WebApplication1 API.

---

## Prerequisites

1. **API Running**: Ensure the API is running
   ```powershell
   dotnet run
   ```
   - API URL: `https://localhost:7001` (or `http://localhost:5000` if configured)
   - Scalar UI: `https://localhost:7001/scalar`

2. **Testing Tools**: Use any of these
   - **Postman** (recommended for UI)
   - **Thunder Client** (VS Code extension)
   - **REST Client** (VS Code extension)
   - **cURL** (command line)
   - **Scalar UI** (built-in browser)

3. **Database**: SQLite database (`app.db`) must exist
   ```powershell
   dotnet ef database update
   ```

---

## Endpoint: POST /api/auth/register

### Purpose
Register a new user account

### Request
```http
POST https://localhost:7001/api/auth/register
Content-Type: application/json

{
  "username": "johndoe",
  "email": "john@example.com",
  "password": "SecurePassword123!",
  "confirmPassword": "SecurePassword123!"
}
```

### Response (201 Created)
```json
{
  "token": "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...",
  "username": "johndoe",
  "email": "john@example.com",
  "expiresAt": "2026-03-08T10:30:45.123Z"
}
```

### Test Cases

#### ✅ Valid Registration
```json
{
  "username": "johndoe",
  "email": "john@example.com",
  "password": "SecurePassword123!",
  "confirmPassword": "SecurePassword123!"
}
```
**Expected**: 201 Created + JWT token

#### ❌ Duplicate Email
```json
{
  "username": "janedoe",
  "email": "john@example.com",
  "password": "SecurePassword123!",
  "confirmPassword": "SecurePassword123!"
}
```
**Expected**: 400 Bad Request - "Email already registered"

#### ❌ Passwords Don't Match
```json
{
  "username": "bobsmith",
  "email": "bob@example.com",
  "password": "SecurePassword123!",
  "confirmPassword": "DifferentPassword123!"
}
```
**Expected**: 400 Bad Request - "Passwords do not match"

#### ❌ Password Too Short
```json
{
  "username": "alice",
  "email": "alice@example.com",
  "password": "Short1!",
  "confirmPassword": "Short1!"
}
```
**Expected**: 400 Bad Request - "Password must be at least 8 characters"

#### ❌ Invalid Email Format
```json
{
  "username": "charlie",
  "email": "not-an-email",
  "password": "SecurePassword123!",
  "confirmPassword": "SecurePassword123!"
}
```
**Expected**: 400 Bad Request - "Invalid email format"

---

## Endpoint: POST /api/auth/login

### Purpose
Authenticate user and get JWT token

### Request
```http
POST https://localhost:7001/api/auth/login
Content-Type: application/json

{
  "email": "john@example.com",
  "password": "SecurePassword123!"
}
```

### Response (200 OK)
```json
{
  "token": "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...",
  "username": "johndoe",
  "email": "john@example.com",
  "expiresAt": "2026-03-08T10:30:45.123Z"
}
```

### Test Cases

#### ✅ Valid Login
```json
{
  "email": "john@example.com",
  "password": "SecurePassword123!"
}
```
**Expected**: 200 OK + JWT token

#### ❌ Invalid Email
```json
{
  "email": "nonexistent@example.com",
  "password": "SecurePassword123!"
}
```
**Expected**: 401 Unauthorized - "Invalid email or password"

#### ❌ Invalid Password
```json
{
  "email": "john@example.com",
  "password": "WrongPassword123!"
}
```
**Expected**: 401 Unauthorized - "Invalid email or password"

#### ❌ Missing Required Fields
```json
{
  "email": "john@example.com"
}
```
**Expected**: 400 Bad Request

---

## Endpoint: POST /api/auth/change-password

### Purpose
Change password for authenticated user (requires JWT token)

### Request
```http
POST https://localhost:7001/api/auth/change-password
Content-Type: application/json
Authorization: Bearer eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...

{
  "currentPassword": "SecurePassword123!",
  "newPassword": "NewSecurePassword456!",
  "confirmPassword": "NewSecurePassword456!"
}
```

### Response (204 No Content)
```
(empty response body)
```

### Test Cases

#### ✅ Valid Password Change
Headers:
```
Authorization: Bearer <valid-jwt-token>
```
Body:
```json
{
  "currentPassword": "SecurePassword123!",
  "newPassword": "NewSecurePassword456!",
  "confirmPassword": "NewSecurePassword456!"
}
```
**Expected**: 204 No Content

#### ❌ Missing JWT Token
```http
POST https://localhost:7001/api/auth/change-password
(no Authorization header)
```
**Expected**: 401 Unauthorized

#### ❌ Invalid Current Password
```json
{
  "currentPassword": "WrongPassword!",
  "newPassword": "NewSecurePassword456!",
  "confirmPassword": "NewSecurePassword456!"
}
```
**Expected**: 401 Unauthorized - "Current password is incorrect"

#### ❌ New Passwords Don't Match
```json
{
  "currentPassword": "SecurePassword123!",
  "newPassword": "NewSecurePassword456!",
  "confirmPassword": "DifferentPassword456!"
}
```
**Expected**: 400 Bad Request - "Passwords do not match"

#### ❌ Expired or Invalid Token
```
Authorization: Bearer invalid.token.here
```
**Expected**: 401 Unauthorized

---

## Endpoint: POST /api/auth/forgot-password

### Purpose
Reset password without authentication (basic reset - no email verification)

### Request
```http
POST https://localhost:7001/api/auth/forgot-password
Content-Type: application/json

{
  "email": "john@example.com",
  "newPassword": "ResetPassword789!"
}
```

### Response (204 No Content)
```
(empty response body)
```

### Test Cases

#### ✅ Valid Password Reset
```json
{
  "email": "john@example.com",
  "newPassword": "ResetPassword789!"
}
```
**Expected**: 204 No Content

#### ❌ User Not Found
```json
{
  "email": "nonexistent@example.com",
  "newPassword": "ResetPassword789!"
}
```
**Expected**: 404 Not Found - "User with this email not found"

#### ❌ Invalid Email Format
```json
{
  "email": "not-an-email",
  "newPassword": "ResetPassword789!"
}
```
**Expected**: 400 Bad Request - "Invalid email format"

#### ❌ Password Too Short
```json
{
  "email": "john@example.com",
  "newPassword": "Short1!"
}
```
**Expected**: 400 Bad Request - "Password must be at least 8 characters"

---

## JWT Token Usage

### Get Token from Register/Login Response
```json
{
  "token": "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9.eyJVc2VySWQiOiI...",
  "username": "johndoe",
  "email": "john@example.com",
  "expiresAt": "2026-03-08T10:30:45.123Z"
}
```

### Use Token in Subsequent Requests
Copy the `token` value and add it to the `Authorization` header:

```http
Authorization: Bearer eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...
```

### Token Expiration
- Tokens expire after **7 days**
- After expiration, user must login again
- Expired token returns **401 Unauthorized**

### Decode JWT (for debugging)
Use https://jwt.io/ to decode and inspect token claims:
```json
{
  "UserId": "b5a7c8e1-2f3a-4d5b-8c9e-1a2f3c4d5e6f",
  "email": "john@example.com",
  "name": "johndoe",
  "exp": 1741521045
}
```

---

## Testing with cURL

### Register
```bash
curl -X POST https://localhost:7001/api/auth/register \
  -H "Content-Type: application/json" \
  -d '{
    "username": "johndoe",
    "email": "john@example.com",
    "password": "SecurePassword123!",
    "confirmPassword": "SecurePassword123!"
  }'
```

### Login
```bash
curl -X POST https://localhost:7001/api/auth/login \
  -H "Content-Type: application/json" \
  -d '{
    "email": "john@example.com",
    "password": "SecurePassword123!"
  }'
```

### Change Password (with token)
```bash
curl -X POST https://localhost:7001/api/auth/change-password \
  -H "Content-Type: application/json" \
  -H "Authorization: Bearer eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9..." \
  -d '{
    "currentPassword": "SecurePassword123!",
    "newPassword": "NewSecurePassword456!",
    "confirmPassword": "NewSecurePassword456!"
  }'
```

### Forgot Password
```bash
curl -X POST https://localhost:7001/api/auth/forgot-password \
  -H "Content-Type: application/json" \
  -d '{
    "email": "john@example.com",
    "newPassword": "ResetPassword789!"
  }'
```

---

## Testing with Thunder Client (VS Code)

1. Install **Thunder Client** extension
2. Create new request
3. Set method to `POST`
4. Set URL to `https://localhost:7001/api/auth/login`
5. Go to **Body** tab
6. Select **JSON** and paste:
   ```json
   {
     "email": "john@example.com",
     "password": "SecurePassword123!"
   }
   ```
7. Click **Send**
8. Copy the `token` from response
9. For authorized endpoints, add header:
   - Key: `Authorization`
   - Value: `Bearer <paste-token-here>`

---

## Testing with REST Client (VS Code)

Create a file `test.http`:

```http
### Register
POST https://localhost:7001/api/auth/register
Content-Type: application/json

{
  "username": "johndoe",
  "email": "john@example.com",
  "password": "SecurePassword123!",
  "confirmPassword": "SecurePassword123!"
}

### Login
POST https://localhost:7001/api/auth/login
Content-Type: application/json

{
  "email": "john@example.com",
  "password": "SecurePassword123!"
}

### Change Password (requires token from login response)
POST https://localhost:7001/api/auth/change-password
Content-Type: application/json
Authorization: Bearer eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...

{
  "currentPassword": "SecurePassword123!",
  "newPassword": "NewSecurePassword456!",
  "confirmPassword": "NewSecurePassword456!"
}

### Forgot Password
POST https://localhost:7001/api/auth/forgot-password
Content-Type: application/json

{
  "email": "john@example.com",
  "newPassword": "ResetPassword789!"
}
```

---

## Common HTTP Status Codes

| Code | Meaning | Example |
|------|---------|---------|
| 200 | OK | Successful login |
| 201 | Created | User registered |
| 204 | No Content | Password changed successfully |
| 400 | Bad Request | Invalid input/validation error |
| 401 | Unauthorized | Invalid credentials or expired token |
| 404 | Not Found | User not found in forgot-password |
| 500 | Server Error | Unexpected server error (check logs) |

---

## Debugging Tips

### Check Logs
```bash
# View real-time logs
dotnet run

# Logs are also saved to: logs/log.txt
```

### Database Inspection
```bash
# Install SQLite CLI (if needed)
# Then inspect the database
sqlite3 app.db "SELECT * FROM Users;"
```

### JWT Token Debugging
1. Go to https://jwt.io/
2. Paste your token
3. Verify claims and expiration time
4. Make sure "Verify Signature" is checked

### Enable Detailed Errors
Add to `appsettings.Development.json`:
```json
{
  "Logging": {
    "LogLevel": {
      "Default": "Debug",
      "Microsoft.EntityFrameworkCore": "Debug"
    }
  }
}
```

---

## Test Workflow

### Complete Flow
1. **Register** a new user
   - Receive JWT token
   
2. **Login** with registered credentials
   - Get new JWT token
   
3. **Change Password** using token from step 2
   - Password updated
   
4. **Login** again with new password
   - Token received
   
5. **Forgot Password** to reset (without auth)
   - Password reset
   
6. **Login** with reset password
   - Token received

---

## Performance Testing

### Test High-Volume Requests
```bash
# Using Apache Bench (ab):
ab -n 1000 -c 10 -p payload.json -T application/json https://localhost:7001/api/auth/login

# Where payload.json contains:
# {"email": "john@example.com", "password": "SecurePassword123!"}
```

### Expected Performance
- **Register**: < 200ms
- **Login**: < 150ms
- **Change Password**: < 200ms
- **Forgot Password**: < 200ms

---

## Security Testing

### ✅ Test Security Features
1. Cannot expose password hash in response
2. JWT signature verification works
3. Token expiration enforced
4. Unique email constraint works
5. Password hashing is salted and unique

### ❌ Test Attack Scenarios
1. SQL Injection: Try `' OR '1'='1` in email field
2. Invalid JSON: Test malformed requests
3. Missing fields: Send incomplete payloads
4. Expired tokens: Wait 7 days (or manipulate token)

---

## Continuous Integration Testing

### Automated Test Command
```bash
# Build
dotnet build

# Run tests (if test project exists)
dotnet test

# Run API
dotnet run
```

---

## Troubleshooting

| Issue | Solution |
|-------|----------|
| 401 Unauthorized on /change-password | Ensure JWT token is in Authorization header |
| Database file not found | Run `dotnet ef database update` |
| Port already in use | Change port in `launchSettings.json` |
| JWT validation fails | Check `appsettings.json` Jwt key & issuer |
| HTTPS errors | Add certificate or use `--no-https` flag |

