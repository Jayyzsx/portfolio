using Microsoft.AspNetCore.Authentication.Cookies;
using Npgsql;
using portfolio.Data;

var builder = WebApplication.CreateBuilder(args);

// ---- The database ----------------------------------------------------------------------------
// The connection string (with the password) is NOT in this repository: it comes from
// user secrets on your computer (see GUIDE.md, step 3).
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Set ConnectionStrings:DefaultConnection in user secrets (see GUIDE.md).");

// Transaction Pooler (port 6543) compatible settings. Keep automatic prepared statements
// disabled because transaction pooling does not guarantee a stable backend session.
var npgsqlConnectionString = new NpgsqlConnectionStringBuilder(connectionString)
{
    Timeout = 15,
    CommandTimeout = 30,
    MaxAutoPrepare = 0,
    TcpKeepAlive = true
}.ConnectionString;

var dataSourceBuilder = new NpgsqlDataSourceBuilder(npgsqlConnectionString);
builder.Services.AddSingleton(dataSourceBuilder.Build());

// ---- One repository class per table ----------------------------------------------------------
builder.Services.AddScoped<CourseRepository>();
builder.Services.AddScoped<ProjectRepository>();
builder.Services.AddScoped<ProjectImageRepository>();

// ---- Signing in (extra credit): a cookie, and a login page for the editor side ----------------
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

// ---- Error handling ---------------------------------------------------------------------------
// On localhost, show the real exception and stack trace so backend errors can be diagnosed.
// In production, keep the friendly error page and never expose internal exception details.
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

app.UseAuthentication();   // who is this?
app.UseAuthorization();    // may they enter?

// The Editor area first, then the normal routes.
app.MapControllerRoute(
    name: "areas",
    pattern: "{area:exists}/{controller=Courses}/{action=Index}/{id?}");

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();
