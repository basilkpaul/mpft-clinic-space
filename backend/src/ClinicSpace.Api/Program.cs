using System.Text.Json.Serialization;
using System.Threading.RateLimiting;
using ClinicSpace.Api.Endpoints;
using ClinicSpace.Api.Errors;
using ClinicSpace.Api.Security;
using ClinicSpace.Application;
using ClinicSpace.Infrastructure;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;

var builder = WebApplication.CreateBuilder(args);

// ---- Application layers -----------------------------------------------------------------
builder.Services.AddApplication(builder.Configuration);
builder.Services.AddInfrastructure(builder.Configuration);

// ---- HTTP / JSON / errors ---------------------------------------------------------------
builder.Services.ConfigureHttpJsonOptions(options =>
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<ApiExceptionHandler>();
builder.Services.AddHealthChecks();

// ---- Authentication: HttpOnly cookie (lightweight stand-in for Microsoft Entra ID) -------
builder.Services
    .AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.Cookie.Name = "mpft.clinicspace.auth";
        options.Cookie.HttpOnly = true;
        options.Cookie.SameSite = SameSiteMode.Strict;
        options.Cookie.SecurePolicy = builder.Environment.IsDevelopment()
            ? CookieSecurePolicy.SameAsRequest
            : CookieSecurePolicy.Always;
        options.ExpireTimeSpan = TimeSpan.FromHours(8);
        options.SlidingExpiration = true;

        // This is an API: answer with status codes instead of redirecting to a login page.
        options.Events.OnRedirectToLogin = context =>
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            return Task.CompletedTask;
        };
        options.Events.OnRedirectToAccessDenied = context =>
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            return Task.CompletedTask;
        };
    });

builder.Services.AddAuthorizationBuilder()
    // Secure by default: every endpoint requires a signed-in user unless marked AllowAnonymous.
    .SetFallbackPolicy(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build())
    .AddPolicy(AuthPolicies.AdministratorOnly, policy => policy.RequireRole(AuthPolicies.AdministratorRole))
    .AddPolicy(AuthPolicies.RequesterOnly, policy => policy.RequireRole(AuthPolicies.RequesterRole));

// ---- Brute-force protection for sign-in -------------------------------------------------
var loginPermitLimit = builder.Configuration.GetValue("RateLimiting:LoginAttemptsPerMinute", 10);
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy(AuthPolicies.LoginRateLimit, context =>
        RateLimitPartition.GetFixedWindowLimiter(
            context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = loginPermitLimit,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0,
            }));
});

var app = builder.Build();

// ---- Pipeline ---------------------------------------------------------------------------
app.UseExceptionHandler();
app.UseStatusCodePages();

if (!app.Environment.IsDevelopment())
{
    app.UseHsts();
    app.UseHttpsRedirection();
}

app.UseMiddleware<SecurityHeadersMiddleware>();

// Serve the built React app only when it has been built into wwwroot (`npm run build:api`).
// In development the SPA runs on the Vite dev server instead, so there is nothing to serve here.
var webRoot = app.Environment.WebRootPath ?? Path.Combine(app.Environment.ContentRootPath, "wwwroot");
var hasBuiltSpa = File.Exists(Path.Combine(webRoot, "index.html"));
if (hasBuiltSpa)
{
    app.UseDefaultFiles();
    app.UseStaticFiles();
}

app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();
app.UseMiddleware<AntiForgeryHeaderMiddleware>();

app.MapAuthEndpoints();
app.MapLocationEndpoints();
app.MapRequestEndpoints();
app.MapAdminRequestEndpoints();
app.MapHealthChecks("/health").AllowAnonymous();

// Unknown API routes are 404s rather than falling through to the single-page app.
app.Map("/api/{**path}", () => Results.Problem(title: "Not found", statusCode: StatusCodes.Status404NotFound))
    .AllowAnonymous();

if (hasBuiltSpa)
{
    app.MapFallbackToFile("index.html").AllowAnonymous();
}

await app.Services.InitialiseDatabaseAsync();
await app.RunAsync();

/// <summary>Exposed so integration tests can use WebApplicationFactory&lt;Program&gt;.</summary>
public partial class Program;
