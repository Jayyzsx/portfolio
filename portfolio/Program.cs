using Microsoft.AspNetCore.Authentication.Cookies;
using Npgsql;
using portfolio.Data;

var builder = WebApplication.CreateBuilder(args);

// ---- The database ----------------------------------------------------------------------------
// The connection string (with the password) is NOT in this repository: it comes from
// user secrets on your computer (see GUIDE.md, step 3).
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Set ConnectionStrings:DefaultConnection in user secrets (see GUIDE.md).");

builder.Services.AddSingleton(NpgsqlDataSource.Create(connectionString));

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

// ---- Friendly pages: unexpected errors, and 404 ----------------------------------------------
app.UseExceptionHandler("/Home/Error");                                  // anything unexpected
app.UseStatusCodePagesWithReExecute("/Home/Status", "?code={0}");    // 404 and friends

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
