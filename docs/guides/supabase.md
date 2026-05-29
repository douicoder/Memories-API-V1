# Supabase Database Setup Guide

This guide explains how to set up Supabase as your database provider for WebApplication1.

## Prerequisites

- A Supabase account ([supabase.com](https://supabase.com))
- A Supabase project created

## Step 1: Create a Supabase Project

1. Go to [supabase.com](https://supabase.com) and sign in
2. Click "New Project"
3. Enter project details:
   - **Name**: WebApplication1
   - **Database Password**: Generate a strong password (save it!)
   - **Region**: Choose closest to your users
4. Click "Create new project"
5. Wait for the project to be provisioned (may take a few minutes)

## Step 2: Get Your Connection String

1. In your Supabase project dashboard, go to **Settings** > **Database**
2. Scroll to **Connection string** section
3. Select **URI** format
4. Copy the connection string - it will look like:
   ```
   postgresql://postgres:[YOUR-PASSWORD]@db.[YOUR-PROJECT-REF].supabase.co:5432/postgres
   ```

5. Convert it to Npgsql format for appsettings.json:
   ```
   Host=db.[YOUR-PROJECT-REF].supabase.co;Port=5432;Database=postgres;Username=postgres;Password=[YOUR-PASSWORD]
   ```

## Step 3: Configure WebApplication1

### Update appsettings.json

```json
{
  "Database": {
    "Provider": "Supabase"
  },
  "ConnectionStrings": {
    "DefaultConnection": "Data Source=Data\\app.db;",
    "SupabaseConnection": "Host=db.your-project-ref.supabase.co;Port=5432;Database=postgres;Username=postgres;Password=your-password"
  }
}
```

### Important Security Note

For production, consider:
- Moving sensitive connection strings to environment variables
- Using Supabase's Row Level Security (RLS) for additional protection
- Not committing credentials to version control

## Step 4: Create Database Schema

In Supabase Dashboard > **SQL Editor**, run the following schema:

```sql
-- Enable UUID extension
CREATE EXTENSION IF NOT EXISTS "uuid-ossp";

-- Users table
CREATE TABLE IF NOT EXISTS "Users" (
    "Id" uuid PRIMARY KEY DEFAULT uuid_generate_v4(),
    "Username" VARCHAR(100) NOT NULL UNIQUE,
    "Email" VARCHAR(256) NOT NULL UNIQUE,
    "PasswordHash" TEXT NOT NULL,
    "CreatedAt" TIMESTAMP NOT NULL DEFAULT NOW(),
    "IsEmailVerified" BOOLEAN NOT NULL DEFAULT FALSE
);

-- Codes table (for verification/password reset)
CREATE TABLE IF NOT EXISTS "CodesTable" (
    "Id" uuid PRIMARY KEY DEFAULT uuid_generate_v4(),
    "Email" VARCHAR(256) NOT NULL,
    "Code" VARCHAR(20) NOT NULL,
    "Thing" VARCHAR(50) NOT NULL,
    "ExpiryDateTime" TIMESTAMP NOT NULL
);

-- Memories table
CREATE TABLE IF NOT EXISTS "Memories" (
    "Id" uuid PRIMARY KEY DEFAULT uuid_generate_v4(),
    "UserId" uuid NOT NULL REFERENCES "Users"("Id") ON DELETE CASCADE,
    "ClientGeneratedId" uuid NOT NULL,
    "Title" VARCHAR(120) NOT NULL,
    "Content" TEXT NOT NULL,
    "Emoji" VARCHAR(10) NOT NULL,
    "UserCreatedAt" TIMESTAMP NOT NULL,
    "ServerCreatedAt" TIMESTAMP NOT NULL DEFAULT NOW(),
    "UpdatedAt" TIMESTAMP
);

-- Note: MemoryImages table is orphaned - not used by the application. Use Media table instead.

-- Media table (images) - BYTEA for binary data
CREATE TABLE IF NOT EXISTS "Media" (
    "Id" uuid PRIMARY KEY DEFAULT uuid_generate_v4(),
    "MemoryId" uuid NOT NULL REFERENCES "Memories"("Id") ON DELETE CASCADE,
    "ImageData" BYTEA NOT NULL
);

-- Letters table
CREATE TABLE IF NOT EXISTS "Letters" (
    "Id" uuid PRIMARY KEY DEFAULT uuid_generate_v4(),
    "UserId" uuid NOT NULL REFERENCES "Users"("Id") ON DELETE CASCADE,
    "ClientGeneratedId" uuid NOT NULL,
    "Title" VARCHAR(500) NOT NULL,
    "Content" TEXT NOT NULL,
    "UserCreatedAt" TIMESTAMP NOT NULL,
    "ServerCreatedAt" TIMESTAMP NOT NULL DEFAULT NOW(),
    "UnlockDate" TIMESTAMP NOT NULL,
    "UpdatedAt" TIMESTAMP,
    "IsOpened" BOOLEAN NOT NULL DEFAULT FALSE,
    "OpenedAt" TIMESTAMP
);

-- Questions table
CREATE TABLE IF NOT EXISTS "Questions" (
    "Id" uuid PRIMARY KEY DEFAULT uuid_generate_v4(),
    "MemoryId" uuid NOT NULL REFERENCES "Memories"("Id") ON DELETE CASCADE,
    "Content" VARCHAR(1000) NOT NULL,
    "Answer" TEXT,
    "IsAnswered" BOOLEAN NOT NULL DEFAULT FALSE,
    "CreatedAt" TIMESTAMP NOT NULL DEFAULT NOW(),
    "AnsweredAt" TIMESTAMP
);

-- Create indexes for performance
CREATE INDEX IF NOT EXISTS "IX_CodesTable_Email" ON "CodesTable"("Email");
CREATE INDEX IF NOT EXISTS "IX_CodesTable_ExpiryDateTime" ON "CodesTable"("ExpiryDateTime");
CREATE INDEX IF NOT EXISTS "IX_Memories_UserId" ON "Memories"("UserId");
CREATE INDEX IF NOT EXISTS "IX_Memories_UserCreatedAt" ON "Memories"("UserCreatedAt");
CREATE INDEX IF NOT EXISTS "IX_Memories_Emoji" ON "Memories"("Emoji");
CREATE INDEX IF NOT EXISTS "IX_Memories_ClientGeneratedId" ON "Memories"("ClientGeneratedId");
CREATE INDEX IF NOT EXISTS "IX_Media_MemoryId" ON "Media"("MemoryId");
CREATE INDEX IF NOT EXISTS "IX_Letters_UserId" ON "Letters"("UserId");
CREATE INDEX IF NOT EXISTS "IX_Letters_UnlockDate" ON "Letters"("UnlockDate");
CREATE INDEX IF NOT EXISTS "IX_Letters_ServerCreatedAt" ON "Letters"("ServerCreatedAt");
CREATE INDEX IF NOT EXISTS "IX_Letters_ClientGeneratedId" ON "Letters"("ClientGeneratedId");
CREATE INDEX IF NOT EXISTS "IX_Questions_MemoryId" ON "Questions"("MemoryId");
CREATE INDEX IF NOT EXISTS "IX_Questions_CreatedAt" ON "Questions"("CreatedAt");
CREATE INDEX IF NOT EXISTS "IX_Questions_IsAnswered" ON "Questions"("IsAnswered");
```

## Step 5: Build and Run

```powershell
dotnet build
dotnet run
```

The application will now connect to Supabase instead of SQLite.

## Switching Back to SQLite

To switch back to SQLite, update appsettings.json:

```json
{
  "Database": {
    "Provider": "Sqlite"
  }
}
```

## Troubleshooting

### Connection Issues

1. Verify your connection string is correct
2. Check that your Supabase project is not paused (free tier limitation)
3. Ensure your IP is whitelisted in Supabase > Settings > Database

### SSL Connection

Npgsql requires SSL. The connection string should work as-is, but if you have issues:

```
Host=db.your-project.supabase.co;Port=5432;Database=postgres;Username=postgres;Password=your-password;SSL Mode=Require
```

### Migration Issues

When switching providers, you cannot use EF Core migrations across different database types. Either:
1. Manually create the schema in Supabase (as shown above)
2. Use `dotnet ef database update` only if starting from scratch with the same provider

## Supabase CLI (Optional)

For local development, you can use Supabase CLI:

```bash
# Install Supabase CLI
npm install -g supabase

# Login
supabase login

# Link to your project
supabase link --project-ref your-project-ref

# Pull remote schema
supabase db pull

# Start local instance
supabase start
```

## Next Steps

- Consider enabling Row Level Security (RLS) in Supabase for additional security
- Set up database backups in Supabase dashboard
- Monitor database usage in Supabase Analytics

---

## Row Level Security (RLS)

Row Level Security (RLS) provides an additional layer of security by ensuring users can only access their own data directly at the database level.

### Why Enable RLS?

Even though your API already enforces ownership checks, RLS provides:
- **Defense in depth**: Protection against application bugs
- **Direct database access protection**: Prevents unauthorized access if API is bypassed
- **Compliance**: Meets data isolation requirements
- **Audit trail**: RLS policies can be logged

### Enabling RLS

Run this SQL in Supabase SQL Editor to enable RLS and create policies:

```sql
-- Enable RLS on all tables
ALTER TABLE "Users" ENABLE ROW LEVEL SECURITY;
ALTER TABLE "CodesTable" ENABLE ROW LEVEL SECURITY;
ALTER TABLE "Memories" ENABLE ROW LEVEL SECURITY;
ALTER TABLE "Media" ENABLE ROW LEVEL SECURITY;
ALTER TABLE "Letters" ENABLE ROW LEVEL SECURITY;
ALTER TABLE "Questions" ENABLE ROW LEVEL SECURITY;

-- Users table: Only allow users to see their own row
-- (For auth purposes, we typically don't want users reading all users)
-- This is commented out - manage users through API only
-- CREATE POLICY "Users can view own profile" ON "Users"
--     FOR SELECT USING (auth.uid() = "Id");

-- CodesTable: No RLS needed - used for verification codes, not user-specific
-- (Verification codes are looked up by email, not user_id)

-- Memories: Users can only access their own memories
CREATE POLICY "Users can view own memories" ON "Memories"
    FOR SELECT USING (auth.uid() = "UserId");

CREATE POLICY "Users can insert own memories" ON "Memories"
    FOR INSERT WITH CHECK (auth.uid() = "UserId");

CREATE POLICY "Users can update own memories" ON "Memories"
    FOR UPDATE USING (auth.uid() = "UserId");

CREATE POLICY "Users can delete own memories" ON "Memories"
    FOR DELETE USING (auth.uid() = "UserId");

-- Media: Users can only access media for their own memories
CREATE POLICY "Users can view own media" ON "Media"
    FOR SELECT USING (
        EXISTS (
            SELECT 1 FROM "Memories" 
            WHERE "Memories"."Id" = "Media"."MemoryId" 
            AND "Memories"."UserId" = auth.uid()
        )
    );

CREATE POLICY "Users can insert own media" ON "Media"
    FOR INSERT WITH CHECK (
        EXISTS (
            SELECT 1 FROM "Memories" 
            WHERE "Memories"."Id" = "Media"."MemoryId" 
            AND "Memories"."UserId" = auth.uid()
        )
    );

CREATE POLICY "Users can delete own media" ON "Media"
    FOR DELETE USING (
        EXISTS (
            SELECT 1 FROM "Memories" 
            WHERE "Memories"."Id" = "Media"."MemoryId" 
            AND "Memories"."UserId" = auth.uid()
        )
    );

-- Letters: Users can only access their own letters
CREATE POLICY "Users can view own letters" ON "Letters"
    FOR SELECT USING (auth.uid() = "UserId");

CREATE POLICY "Users can insert own letters" ON "Letters"
    FOR INSERT WITH CHECK (auth.uid() = "UserId");

CREATE POLICY "Users can update own letters" ON "Letters"
    FOR UPDATE USING (auth.uid() = "UserId");

CREATE POLICY "Users can delete own letters" ON "Letters"
    FOR DELETE USING (auth.uid() = "UserId");

-- Questions: Users can only access questions for their own memories
CREATE POLICY "Users can view own questions" ON "Questions"
    FOR SELECT USING (
        EXISTS (
            SELECT 1 FROM "Memories" 
            WHERE "Memories"."Id" = "Questions"."MemoryId" 
            AND "Memories"."UserId" = auth.uid()
        )
    );

CREATE POLICY "Users can insert own questions" ON "Questions"
    FOR INSERT WITH CHECK (
        EXISTS (
            SELECT 1 FROM "Memories" 
            WHERE "Memories"."Id" = "Questions"."MemoryId" 
            AND "Memories"."UserId" = auth.uid()
        )
    );

CREATE POLICY "Users can update own questions" ON "Questions"
    FOR UPDATE USING (
        EXISTS (
            SELECT 1 FROM "Memories" 
            WHERE "Memories"."Id" = "Questions"."MemoryId" 
            AND "Memories"."UserId" = auth.uid()
        )
    );

CREATE POLICY "Users can delete own questions" ON "Questions"
    FOR DELETE USING (
        EXISTS (
            SELECT 1 FROM "Memories" 
            WHERE "Memories"."Id" = "Questions"."MemoryId" 
            AND "Memories"."UserId" = auth.uid()
        )
    );
```

### Important Notes About RLS with This API

Since your API uses JWT Bearer tokens for authentication (not Supabase Auth), you need to ensure RLS policies work with your auth scheme:

#### Option 1: Use Supabase Auth (Recommended)

If you want RLS to work properly, consider using Supabase Auth instead of custom JWT:

1. Enable Supabase Auth in your Supabase project
2. Update your API to use Supabase Auth client
3. RLS will automatically use `auth.uid()` to identify users

#### Option 2: Disable RLS for API-Only Access

If you're using a custom JWT and the API is the only access point, RLS won't provide additional security because:

- `auth.uid()` returns NULL for non-Supabase auth
- All RLS policies using `auth.uid()` will deny access

In this case, keep RLS disabled and rely on your API's ownership checks.

#### Option 3: Use a Service Role Key (Bypass RLS)

For server-side APIs that handle their own auth:

```sql
-- Keep RLS enabled but use service role key in your API
-- This bypasses RLS entirely
-- Use this only if you trust your API to enforce all access controls
```

To use service role in your connection:
```
Host=db.your-project.supabase.co;Port=5432;Database=postgres;Username=postgres;Password=your-service-role-key
```

**Warning**: Service role bypasses ALL RLS policies. Only use if your API handles all authorization.

### Verifying RLS Policies

Check if RLS is enabled:
```sql
SELECT tablename, rowsecurity 
FROM pg_tables 
WHERE schemaname = 'public';
```

Check existing policies:
```sql
SELECT policyname, cmd, qual, with_check 
FROM pg_policies 
WHERE tablename = 'Memories';
```

### Testing RLS

1. Go to Supabase Dashboard > Table Editor
2. Select a table (e.g., Memories)
3. Click "RLS" tab
4. Test queries with different auth states

### Troubleshooting RLS

**Users getting "Permission denied" errors:**
- Verify RLS is enabled on the table
- Check policy definitions match your requirements
- Ensure the authenticated user ID matches the `UserId` column

**API returns empty results:**
- If using custom JWT, RLS `auth.uid()` returns NULL
- Either disable RLS or switch to Supabase Auth

**Foreign key checks failing:**
- Ensure policies allow reading parent records
- Check INSERT policies for new records

### PostgreSQL DateTime Issue

If you encounter errors like:
```
Cannot write DateTime with Kind=Unspecified to PostgreSQL type 'timestamp with time zone', only UTC is supported
```

The API automatically handles this by enabling legacy timestamp behavior. No additional configuration needed.
