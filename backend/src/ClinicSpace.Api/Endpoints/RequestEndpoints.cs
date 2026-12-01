using ClinicSpace.Api.Security;
using ClinicSpace.Application.Requests;

namespace ClinicSpace.Api.Endpoints;

public static class RequestEndpoints
{
    public static RouteGroupBuilder MapRequestEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/requests").WithTags("Requests");

        group.MapGet("/mine", async (HttpContext http, RequestService service, CancellationToken ct) =>
                Results.Ok(await service.GetMineAsync(http.User.ToCurrentUser(), ct)))
            .RequireAuthorization(AuthPolicies.RequesterOnly)
            .Produces<IReadOnlyList<RequestSummaryDto>>();

        group.MapPost("/", async (CreateRequestCommand command, HttpContext http, RequestService service, CancellationToken ct) =>
            {
                var created = await service.CreateAsync(http.User.ToCurrentUser(), command, ct);
                return Results.Created($"/api/requests/{created.Id}", created);
            })
            .RequireAuthorization(AuthPolicies.RequesterOnly)
            .Produces<RequestDetailDto>(StatusCodes.Status201Created)
            .ProducesValidationProblem();

        // Owner or administrator; anyone else receives 404 (see RequestService.GetByIdAsync).
        group.MapGet("/{id:int}", async (int id, HttpContext http, RequestService service, CancellationToken ct) =>
                Results.Ok(await service.GetByIdAsync(http.User.ToCurrentUser(), id, ct)))
            .Produces<RequestDetailDto>()
            .ProducesProblem(StatusCodes.Status404NotFound);

        return group;
    }
}
