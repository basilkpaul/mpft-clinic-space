using ClinicSpace.Api.Security;
using ClinicSpace.Application.Auth;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;

namespace ClinicSpace.Api.Endpoints;

public static class AuthEndpoints
{
    public static RouteGroupBuilder MapAuthEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/auth").WithTags("Authentication");

        group.MapPost("/login", async (LoginCommand command, AuthService auth, HttpContext http, CancellationToken ct) =>
            {
                var user = await auth.SignInAsync(command, ct);
                if (user is null)
                {
                    // Deliberately vague: do not reveal whether the email exists.
                    return Results.Problem(
                        title: "Sign in failed",
                        detail: "The email address or password is incorrect.",
                        statusCode: StatusCodes.Status401Unauthorized);
                }

                await http.SignInAsync(
                    CookieAuthenticationDefaults.AuthenticationScheme,
                    user.ToPrincipal(CookieAuthenticationDefaults.AuthenticationScheme),
                    new AuthenticationProperties { IsPersistent = false });

                return Results.Ok(user);
            })
            .AllowAnonymous()
            .RequireRateLimiting(AuthPolicies.LoginRateLimit)
            .Produces<UserProfileDto>()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesValidationProblem();

        group.MapPost("/logout", async (HttpContext http) =>
            {
                await http.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
                return Results.NoContent();
            })
            .AllowAnonymous();

        group.MapGet("/me", (HttpContext http) => Results.Ok(http.User.ToCurrentUser().ToProfile()))
            .Produces<UserProfileDto>();

        return group;
    }
}
