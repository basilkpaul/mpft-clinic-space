namespace ClinicSpace.Api.Security;

/// <summary>
/// Defence in depth against CSRF for the cookie-authenticated JSON API. The auth cookie is
/// SameSite=Strict, and state-changing API calls must also carry a custom header. Browsers
/// cannot add custom headers cross-origin without a CORS preflight, which this API never allows.
/// </summary>
public sealed class AntiForgeryHeaderMiddleware(RequestDelegate next)
{
    public const string HeaderName = "X-Requested-With";
    public const string HeaderValue = "XMLHttpRequest";

    public async Task InvokeAsync(HttpContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        var request = context.Request;
        var isUnsafe = !(HttpMethods.IsGet(request.Method) || HttpMethods.IsHead(request.Method) || HttpMethods.IsOptions(request.Method));

        if (isUnsafe &&
            request.Path.StartsWithSegments("/api", StringComparison.OrdinalIgnoreCase) &&
            !string.Equals(request.Headers[HeaderName], HeaderValue, StringComparison.Ordinal))
        {
            context.Response.StatusCode = StatusCodes.Status400BadRequest;
            await Results.Problem(
                title: "Missing request header",
                detail: $"State-changing requests must include the '{HeaderName}: {HeaderValue}' header.",
                statusCode: StatusCodes.Status400BadRequest).ExecuteAsync(context);
            return;
        }

        await next(context);
    }
}
