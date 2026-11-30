using System.Text.Json.Serialization;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using SmartHelpdesk.Api.Data;
using SmartHelpdesk.Api.Services;

var sourceRoot = Path.GetFullPath("../../..", AppContext.BaseDirectory);
var contentRoot = Environment.GetEnvironmentVariable("HELPDESK_CONTENT_ROOT") ?? (File.Exists(Path.Combine(sourceRoot, "SmartHelpdesk.Api.csproj")) ? sourceRoot : AppContext.BaseDirectory);
var builder = WebApplication.CreateBuilder(new WebApplicationOptions { Args = args, ContentRootPath = contentRoot });
builder.Services.AddDbContext<HelpdeskDbContext>((services, o) =>
{
    var config = services.GetRequiredService<IConfiguration>();
    var env = services.GetRequiredService<IWebHostEnvironment>();
    var database = Path.GetFullPath(config["Paths:Database"] ?? "App_Data/helpdesk.db", env.ContentRootPath);
    Directory.CreateDirectory(Path.GetDirectoryName(database)!);
    o.UseSqlite(new SqliteConnectionStringBuilder { DataSource = database, ForeignKeys = true }.ToString());
});
builder.Services.AddIdentity<AppUser, IdentityRole>(o =>
{
    o.Password.RequiredLength = 12; o.User.RequireUniqueEmail = true;
    o.Lockout.MaxFailedAccessAttempts = 5; o.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);
}).AddEntityFrameworkStores<HelpdeskDbContext>().AddDefaultTokenProviders();
builder.Services.ConfigureApplicationCookie(o =>
{
    o.Cookie.Name = "SmartHelpdesk.Auth"; o.Cookie.HttpOnly = true; o.Cookie.SameSite = SameSiteMode.Strict;
    o.Cookie.SecurePolicy = builder.Environment.IsDevelopment() || builder.Environment.IsEnvironment("Testing") ? CookieSecurePolicy.SameAsRequest : CookieSecurePolicy.Always;
    o.ExpireTimeSpan = TimeSpan.FromHours(4); o.SlidingExpiration = true;
    o.Events.OnRedirectToLogin = ctx => { ctx.Response.StatusCode = 401; return Task.CompletedTask; };
    o.Events.OnRedirectToAccessDenied = ctx => { ctx.Response.StatusCode = 403; return Task.CompletedTask; };
});
builder.Services.AddAntiforgery(o => o.HeaderName = "X-XSRF-TOKEN");
// MVC view services supply the framework's AutoValidateAntiforgeryToken filter.
// The application still exposes JSON controllers only.
builder.Services.AddControllersWithViews(o => o.Filters.Add(new AutoValidateAntiforgeryTokenAttribute()))
    .AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddRateLimiter(o =>
{
    o.RejectionStatusCode = 429;
    o.AddPolicy("login", context => RateLimitPartition.GetFixedWindowLimiter(context.Connection.RemoteIpAddress?.ToString() ?? "local", _ => new FixedWindowRateLimiterOptions { PermitLimit = 30, Window = TimeSpan.FromMinutes(1) }));
});
builder.Services.AddSingleton<ITicketClassifier, SavedModelClassifier>();
builder.Services.AddScoped<TicketService>();
var app = builder.Build();
app.Use(async (ctx, next) =>
{
    ctx.Response.Headers["X-Content-Type-Options"] = "nosniff";
    ctx.Response.Headers["Referrer-Policy"] = "same-origin";
    try { await next(ctx); }
    catch (ApiException e) { await Results.Problem(statusCode: e.Status, detail: e.Message).ExecuteAsync(ctx); }
    catch (DbUpdateConcurrencyException) { await Results.Problem(statusCode: 409, detail: "Ticket changed in another request. Refresh and try again.").ExecuteAsync(ctx); }
    catch (Exception e)
    {
        app.Logger.LogError(e, "Request failed: {Method} {Path}", ctx.Request.Method, ctx.Request.Path);
        await Results.Problem(statusCode: 500, detail: "The request could not be completed. Please try again.").ExecuteAsync(ctx);
    }
});
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.MapGet("/api/health", () => new { status = "ok" });
if (app.Environment.IsDevelopment())
{
    using var scope = app.Services.CreateScope();
    await scope.ServiceProvider.GetRequiredService<HelpdeskDbContext>().Database.MigrateAsync();
    if (app.Configuration.GetValue<bool>("SeedDemo")) await DemoSeeder.Seed(scope.ServiceProvider);
}
app.Run();
public partial class Program;
