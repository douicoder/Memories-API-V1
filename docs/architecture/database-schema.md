# Database Schema

## Overview
SQLite database with the following tables. Easily switchable to SQL Server or PostgreSQL.

---

## Table: Users

| Column | Type | Constraints | Description |
|--------|------|-------------|-------------|
| `Id` | GUID | PRIMARY KEY, NOT NULL | Unique user identifier |
| `Username` | TEXT | UNIQUE, NOT NULL, MAX(100) | Username for login |
| `Email` | TEXT | UNIQUE, NOT NULL, MAX(256) | Email address (unique) |
| `PasswordHash` | TEXT | NOT NULL | Hashed password using PasswordHasher<User> |
| `CreatedAt` | DATETIME | NOT NULL | UTC timestamp of account creation |

---

## Indexes

```sql
CREATE UNIQUE INDEX IX_Users_Email ON Users(Email);
CREATE UNIQUE INDEX IX_Users_Username ON Users(Username);
```

---

## Entity Relationships
Currently, the User table is standalone. Future relationships can be added:
- Posts (One-to-Many): A user can have many posts
- Roles (Many-to-Many): A user can have multiple roles
- RefreshTokens (One-to-Many): A user can have multiple refresh tokens

---

## Data Types Mapping

| .NET Type | SQLite | SQL Server | PostgreSQL |
|-----------|--------|------------|------------|
| `Guid` | GUID | UNIQUEIDENTIFIER | UUID |
| `string` | TEXT | NVARCHAR | VARCHAR |
| `DateTime` | DATETIME | DATETIME2 | TIMESTAMP |

---

## Sample Query Examples

### Create User
```sql
INSERT INTO Users (Id, Username, Email, PasswordHash, CreatedAt)
VALUES (
  'b5a7c8e1-2f3a-4d5b-8c9e-1a2f3c4d5e6f',
  'johndoe',
  'john@example.com',
  'AQAAAAIAAYagAAAAEKrQX...',
  '2026-03-01 10:30:45'
);
```

### Find User by Email
```sql
SELECT * FROM Users WHERE Email = 'john@example.com';
```

### Update Password
```sql
UPDATE Users 
SET PasswordHash = 'AQAAAAIAAYagAAAAEKrQX...'
WHERE Id = 'b5a7c8e1-2f3a-4d5b-8c9e-1a2f3c4d5e6f';
```

### List All Users
```sql
SELECT Id, Username, Email, CreatedAt FROM Users;
```

---

## Database File Location

- **SQLite**: `app.db` (in project root)
- **Connection String**: `Data Source=app.db` (appsettings.json)

---

## Migration Management

### Create Initial Migration
```powershell
dotnet ef migrations add InitialCreate
```

### Apply Migrations
```powershell
dotnet ef database update
```

### Rollback Migration
```powershell
dotnet ef database update <PreviousMigrationName>
```

### Remove Latest Migration
```powershell
dotnet ef migrations remove
```

---

## Switching Databases

### SQLite (Current)
```csharp
options.UseSqlite(builder.Configuration.GetConnectionString("DefaultConnection"));
```

### SQL Server
```csharp
options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection"));
```

Connection string:
```json
"DefaultConnection": "Server=.;Database=WebApplication1;Trusted_Connection=true;TrustServerCertificate=true;"
```

### PostgreSQL
```csharp
options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection"));
```

Connection string:
```json
"DefaultConnection": "Host=localhost;Database=webapplication1;Username=postgres;Password=password"
```

---

## Security Notes

- ✅ Email & Username have unique constraints to prevent duplicates
- ✅ PasswordHash is never exposed in API responses
- ✅ Passwords are hashed using ASP.NET Core Identity's PasswordHasher<User>
- ✅ All queries are parameterized (EF Core default)
- ✅ No SQL injection vulnerabilities

---

## Performance Considerations

- **Indexes**: Email and Username are indexed for fast lookups during login
- **Database Size**: SQLite is lightweight (~5MB per 10,000 users initially)
- **Scalability**: Switch to SQL Server/PostgreSQL when needed

---

## Future Enhancements

- [ ] Add role-based access control (RBAC)
- [ ] Add refresh token storage for better JWT refresh flow
- [ ] Add audit trail (CreatedBy, ModifiedAt, ModifiedBy)
- [ ] Add soft delete support (IsDeleted, DeletedAt)
- [ ] Add user profile table (FirstName, LastName, Phone, etc.)
