using Microsoft.AspNetCore.Authentication.Cookies;
using Npgsql;
using portfolio.Data;
using portfolio.Services;

var builder = WebApplication.CreateBuilder(args);

// Database credentials are supplied locally through User Secrets in Development,
// or through the ConnectionStrings__DefaultConnection environment variable in production.
var rawConnectionString = builder.Configuration.GetConnectionString("DefaultConnection");

if (string.IsNullOrWhiteSpace(rawConnectionString))
{
    throw new InvalidOperationException(
        "Database connection is not configured. From the repository root (the folder containing portfolio.sln), run: dotnet user-secrets set \"ConnectionStrings:DefaultConnection\" \"Host=YOUR_POOLER_HOST;Port=6543;Database=postgres;Username=YOUR_POOLER_USERNAME;Password=YOUR_DATABASE_PASSWORD;SSL Mode=Require\" --project .\\portfolio\\portfolio.csproj. Replace the placeholders with the Supabase Transaction Pooler values from Dashboard > Connect. Do not put database credentials in appsettings.json or commit them to Git.");
}

var connectionSettings = new NpgsqlConnectionStringBuilder(rawConnectionString);

if (string.IsNullOrWhiteSpace(connectionSettings.Host) ||
    string.IsNullOrWhiteSpace(connectionSettings.Username) ||
    string.IsNullOrWhiteSpace(connectionSettings.Password) ||
    string.IsNullOrWhiteSpace(connectionSettings.Database))
{
    throw new InvalidOperationException(
        "The database connection string is incomplete. Check Host, Database, Username, and Password in User Secrets.");
}

// This project is configured for the Supabase Transaction Pooler.
if (connectionSettings.Port != 6543)
{
    throw new InvalidOperationException(
        "Use the Supabase Transaction Pooler connection details (port 6543), not the direct or session-pooler connection.");
}

connectionSettings.SslMode = SslMode.Require;
connectionSettings.Pooling = true;
connectionSettings.Multiplexing = false;
connectionSettings.MinPoolSize = 0;
connectionSettings.MaxPoolSize = 10;
connectionSettings.ConnectionIdleLifetime = 30;
connectionSettings.Timeout = 15;
connectionSettings.CommandTimeout = 15;
connectionSettings.KeepAlive = 30;

// Supabase Transaction Pooler uses PgBouncer transaction mode. Do not use
// server-side prepared statements because backend sessions can change per transaction.
connectionSettings.MaxAutoPrepare = 0;

// Npgsql normally sends a reset command (DISCARD ALL) when it reuses a pooled connection.
// Through the Supabase transaction pooler that prepended reset can hang, which shows up as
// "Timeout during reading attempt" on the first query after a connection is reused.
connectionSettings.NoResetOnClose = true;

// Npgsql runs a type-loading query when it opens a new physical connection. Behind the Supabase
// pooler that query can hang or report a bogus transaction state ("In multiplexing mode,
// transactions must be started with BeginTransaction"). This app only uses built-in types
// (bigint, text, smallint, date), so skipping that query is safe.
connectionSettings.ServerCompatibilityMode = ServerCompatibilityMode.NoTypeLoading;

var dataSourceBuilder = new NpgsqlDataSourceBuilder(connectionSettings.ConnectionString);
builder.Services.AddSingleton(dataSourceBuilder.Build());

// Repositories
builder.Services.AddScoped<CourseRepository>();
builder.Services.AddScoped<ProjectRepository>();
builder.Services.AddScoped<ProjectImageRepository>();
builder.Services.AddHttpClient<SupabaseStorageService>();

// Editor sign-in uses Editor:Username and Editor:Password from User Secrets.
builder.Services
    .AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Account/Login";
        options.AccessDeniedPath = "/Account/Login";
        options.ExpireTimeSpan = TimeSpan.FromHours(2);
        options.SlidingExpiration = true;
    });

builder.Services.AddControllersWithViews();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseDeveloperExceptionPage();
}
else
{
    app.UseExceptionHandler("/Home/Error");
}

app.UseStatusCodePagesWithReExecute("/Home/Status", "?code={0}");
app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    name: "areas",
    pattern: "{area:exists}/{controller=Courses}/{action=Index}/{id?}");

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

// Safe diagnostic endpoint: confirms the app can reach PostgreSQL without exposing
// the connection string, username, password, or database contents.
app.MapGet("/health/db", async (NpgsqlDataSource dataSource, ILogger<Program> logger,
    CancellationToken cancellationToken) =>
{
    var started = System.Diagnostics.Stopwatch.StartNew();
    try
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken);
        await using var command = new NpgsqlCommand("SELECT 1;", connection);
        var result = await command.ExecuteScalarAsync(cancellationToken);
        started.Stop();

        return Results.Ok(new
        {
            status = result is int value && value == 1 ? "healthy" : "unexpected",
            database = "reachable",
            elapsedMilliseconds = started.ElapsedMilliseconds
        });
    }
    catch (Exception ex) when (ex is NpgsqlException or TimeoutException or OperationCanceledException)
    {
        logger.LogError(ex, "Database health check failed.");
        return Results.Json(new
        {
            status = "unhealthy",
            database = "unreachable",
            message = "The application could not complete a database health check. Review the server logs."
        }, statusCode: StatusCodes.Status503ServiceUnavailable);
    }
});

app.Run();