# Local setup: Supabase Transaction Pooler

This project uses ASP.NET Core, Npgsql, and the Supabase **Transaction Pooler**. Never commit database passwords or editor credentials.

## 1. Get the correct Supabase connection details

In the Supabase Dashboard, open your project and choose **Connect**. Select **Transaction pooler** (not Direct connection and not Session pooler).

Use the exact values shown by Supabase:
- Host: the Transaction Pooler host, commonly ending in `.pooler.supabase.com`
- Port: `6543`
- Database: `postgres`
- User: the pooler username shown by Supabase, commonly `postgres.<project-ref>`
- Password: your database password
- SSL: required

Do not use the direct database host or port 5432 for this project.

## 2. Set the database connection as a User Secret

Open Developer PowerShell at the repository root (the folder containing the `portfolio` project folder). The project already has the User Secrets ID `portfolio-vj-cacho-2026`.

**Recommended: run the setup helper.** It prompts for the Transaction Pooler host, exact pooler username, and database password. The password prompt is masked:

```powershell
powershell -ExecutionPolicy Bypass -File .\\scripts\\configure-database-secret.ps1
```

This writes the connection string to the correct User Secrets store for `portfolio/portfolio.csproj`. It does not modify `appsettings.json` or commit credentials.

Alternatively, if you are already in the folder containing `portfolio.csproj`, run the following command with your real values:

```powershell
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Host=YOUR_POOLER_HOST;Port=6543;Database=postgres;Username=YOUR_POOLER_USERNAME;Password=YOUR_DATABASE_PASSWORD;SSL Mode=Require"
```

Example shape only (not real credentials):

```text
Host=aws-0-region.pooler.supabase.com;Port=6543;Database=postgres;Username=postgres.projectref;Password=YOUR_PASSWORD;SSL Mode=Require
```

The username must be copied exactly from Supabase. Do not assume it if your dashboard displays a different value.

## 3. Set the editor login as User Secrets

Choose your own editor username and a strong, unique password:

```powershell
dotnet user-secrets set "Editor:Username" "YOUR_EDITOR_USERNAME"
dotnet user-secrets set "Editor:Password" "YOUR_STRONG_EDITOR_PASSWORD"
```

These are the credentials for the portfolio's editor login page. They are separate from your Supabase database username and password.

## 4. Configure Supabase Storage for project images

In the Supabase Dashboard, open **Storage** and create a bucket named `portfolio` (or choose your existing bucket). Set the bucket to **Public** because portfolio pages display images using public object URLs. Restrict allowed MIME types to `image/jpeg`, `image/png`, `image/gif`, and `image/webp`, and set the bucket file-size limit to at least 8 MB.

Copy your project URL and a server-side Supabase secret/service-role key from **Project Settings → API**. Add them locally as User Secrets (replace the placeholders):

```powershell
dotnet user-secrets set "Supabase:Url" "https://YOUR_PROJECT_REF.supabase.co"
dotnet user-secrets set "Supabase:SecretKey" "YOUR_SERVER_SIDE_SECRET_KEY"
dotnet user-secrets set "Supabase:Bucket" "portfolio"
```

Use only the server-side secret/service-role key here. Never put it in JavaScript, Razor output, appsettings.json, or GitHub. The app sends it only from the server to Supabase Storage. Existing externally hosted image URLs remain supported.

## 5. Confirm the User Secrets are configured

```powershell
dotnet user-secrets list
```

This command displays secret values. Do not paste its output into GitHub, screenshots, chat, or issue reports. To check only that the keys exist without displaying values, use:

```powershell
$secrets = dotnet user-secrets list
$secrets | ForEach-Object {
    if ($_ -match '^([^=]+)\s*=') { "$($Matches[1]) = configured" }
}
```

Expected keys:
- `ConnectionStrings:DefaultConnection`
- `Editor:Username`
- `Editor:Password`
- `Supabase:Url`
- `Supabase:SecretKey`
- `Supabase:Bucket`

## 6. Prepare the Supabase database

In the Supabase Dashboard, open **SQL Editor** and run these files in order:

1. `portfolio/sql/schema.sql` — creates the schema, tables, keys, and indexes.
2. `portfolio/sql/seed.sql` — inserts the sample courses and projects (only if you want the sample data).
3. `portfolio/sql/migrations/003_fix_project_url_constraints.sql` — run this on an existing database to make the URL checks match the app. It is safe to re-run.

Do not run the seed script repeatedly unless you have checked its insert behavior; it may create duplicate sample records or hit unique constraints.

## 7. Build and run

From the `portfolio` directory:

```powershell
dotnet clean
dotnet restore
dotnet build
dotnet run
```

Open the HTTPS URL printed by `dotnet run` (the configured HTTPS profile normally uses `https://localhost:7022`).

## 8. Verify the database connection

After starting the app, open `https://localhost:7022/health/db` (use the HTTPS URL printed by `dotnet run` if the port differs).

A successful response reports `status: healthy` and `database: reachable`. A 503 response means the app still cannot reach PostgreSQL; check the exact Transaction Pooler host, port 6543, username, password, and Supabase network restrictions. The endpoint never returns credentials.

## 9. Important configuration notes

- `appsettings.json` and `appsettings.Development.json` contain only non-secret defaults.
- User Secrets are local to your development machine and are not committed to Git.
- For production hosting, set the environment variable `ConnectionStrings__DefaultConnection` to the same connection string using the host's secure secret manager. Also set `Editor__Username`, `Editor__Password`, `Supabase__Url`, `Supabase__SecretKey`, and `Supabase__Bucket`.
- Do not add the Supabase secret/service-role key, anon key, JWT secret, or database password to the browser or source control. The Storage secret is used server-side only.
- The app uses a small Npgsql connection pool (maximum 10 connections), disables multiplexing and automatic prepared statements, and retries transient course-detail reads up to three times with short backoff. These settings are intended for Supabase Transaction Pooler mode.
- If `/health/db` succeeds but a course page still times out, the pooler connection is working; inspect the SQL query, table/schema state, and Supabase database load. If health check also fails, focus on connection credentials, network access, or pooler availability.
- Increasing timeouts alone does not prove the database query or network path is healthy.
