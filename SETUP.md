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

Open a terminal in the directory containing `portfolio.csproj` (the `portfolio` folder).

Run this command, replacing each placeholder with the values from Supabase:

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

## 4. Confirm the User Secrets are configured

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

## 5. Prepare the Supabase database

In the Supabase Dashboard, open **SQL Editor**.

- **For a brand-new, empty database:** run `portfolio/sql/schema.sql` once. Then optionally run `portfolio/sql/seed.sql` once for sample courses and projects.
- **For a database that already has the portfolio tables:** do NOT run `schema.sql` or `seed.sql` again. Run only `portfolio/sql/migrations/003_fix_project_url_constraints.sql` to update the URL validation constraints.

Do not run the seed script repeatedly unless you have checked its insert behavior; it may create duplicate sample records or hit unique constraints.

## 6. Build and run

From the `portfolio` directory:

```powershell
dotnet clean
dotnet restore
dotnet build
dotnet run
```

Open the HTTPS URL printed by `dotnet run` (the configured HTTPS profile normally uses `https://localhost:7022`).

## 7. Verify the database connection

After starting the app, open `https://localhost:7022/health/db` (use the HTTPS URL printed by `dotnet run` if the port differs).

A successful response reports `status: healthy` and `database: reachable`. A 503 response means the app still cannot reach PostgreSQL; check the exact Transaction Pooler host, port 6543, username, password, and Supabase network restrictions. The endpoint never returns credentials.

## 8. Important configuration notes

- `appsettings.json` and `appsettings.Development.json` contain only non-secret defaults.
- User Secrets are local to your development machine and are not committed to Git.
- For production hosting, set the environment variable `ConnectionStrings__DefaultConnection` to the same connection string using the host's secure secret manager. Also set `Editor__Username` and `Editor__Password`.
- Do not add the Supabase service-role key, anon key, JWT secret, or database password to the browser or source control. The current Npgsql database connection needs the PostgreSQL pooler connection string only.
- The app uses a small Npgsql connection pool (maximum 10 connections), disables multiplexing and automatic prepared statements, and retries transient course and course-project detail reads up to three attempts with short backoff. These settings are intended for Supabase Transaction Pooler mode.
- If `/health/db` succeeds but a course page still times out, the pooler connection is working; inspect the SQL query, table/schema state, and Supabase database load. If health check also fails, focus on connection credentials, network access, or pooler availability.
- Increasing timeouts alone does not prove the database query or network path is healthy.
