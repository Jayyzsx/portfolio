using Microsoft.AspNetCore.Authentication.Cookies;
using Npgsql;
using portfolio.Data;

var builder = WebApplication.CreateBuilder(args);

// Database credentials are supplied locally through User Secrets in Development,
// or through the ConnectionStrings__DefaultConnection environment variable in production.
var rawConnectionString = builder.Configuration.GetConnectionString("DefaultConnection");

if (string.IsNullOrWhiteSpace(rawConnectionString))
{
    throw new InvalidOperationException(
        "Database connection is not configured. See SETUP.md and set ConnectionStrings:DefaultConnection using dotnet user-secrets.");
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
connectionSettings.Timeout = 15;
connectionSettings.CommandTimeout = 30;
connectionSettings.MaxAutoPrepare = 0;
connectionSettings.TcpKeepAlive = true;

var dataSourceBuilder = new NpgsqlDataSourceBuilder(connectionSettings.ConnectionString);
builder.Services.AddSingleton(dataSourceBuilder.Build());

// Repositories
builder.Services.AddScoped<CourseRepository>();
builder.Services.AddScoped<ProjectRepository>();
builder.Services.AddScoped<ProjectImageRepository>();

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

app.Run();
