using ClinicSpace.Api.Security;
using ClinicSpace.Application.Common;
using ClinicSpace.Application.Requests;
using ClinicSpace.Domain.Requests;

namespace ClinicSpace.Api.Endpoints;

public static class AdminRequestEndpoints
{
    public static RouteGroupBuilder MapAdminRequestEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/admin/requests")
            .WithTags("Administration")
            .RequireAuthorization(AuthPolicies.AdministratorOnly);

        group.MapGet("/", async ([AsParameters] AdminRequestQuery query, HttpContext http, RequestService service, CancellationToken ct) =>
                Results.Ok(await service.SearchAsync(http.User.ToCurrentUser(), query.ToCriteria(), ct)))
            .Produces<PagedResult<RequestSummaryDto>>()
            .ProducesValidationProblem();

        group.MapPost("/{id:int}/accept", (int id, DecideRequestCommand? command, HttpContext http, RequestService service, CancellationToken ct) =>
                DecideAsync(id, RequestDecision.Accept, command, http, service, ct))
            .Produces<RequestDetailDto>()
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPost("/{id:int}/reject", (int id, DecideRequestCommand? command, HttpContext http, RequestService service, CancellationToken ct) =>
                DecideAsync(id, RequestDecision.Reject, command, http, service, ct))
            .Produces<RequestDetailDto>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status409Conflict);

        return group;
    }

    private static async Task<IResult> DecideAsync(
        int id, RequestDecision decision, DecideRequestCommand? command, HttpContext http, RequestService service, CancellationToken ct) =>
        Results.Ok(await service.DecideAsync(http.User.ToCurrentUser(), id, decision, command ?? new DecideRequestCommand(null), ct));

    /// <summary>Query string for the admin list. Strings are parsed here so bad values give friendly errors.</summary>
    public sealed record AdminRequestQuery(string? Status, string? Search, string? SortBy, bool? Descending, int? Page, int? PageSize)
    {
        public RequestSearchCriteria ToCriteria()
        {
            var errors = new Dictionary<string, string[]>();

            RequestStatus? status = null;
            if (!string.IsNullOrWhiteSpace(Status))
            {
                if (Enum.TryParse<RequestStatus>(Status, ignoreCase: true, out var parsed) && Enum.IsDefined(parsed))
                {
                    status = parsed;
                }
                else
                {
                    errors["status"] = ["Status must be Submitted, Accepted or Rejected."];
                }
            }

            var sort = RequestSortField.Submitted;
            if (!string.IsNullOrWhiteSpace(SortBy) &&
                !(Enum.TryParse(SortBy, ignoreCase: true, out sort) && Enum.IsDefined(sort)))
            {
                errors["sortBy"] = ["Sort must be Submitted, Start, Requester or Status."];
            }

            if (errors.Count > 0)
            {
                throw new RequestValidationException(errors);
            }

            return new RequestSearchCriteria
            {
                Status = status,
                Search = Search,
                SortBy = sort,
                Descending = Descending ?? true,
                Page = Page ?? 1,
                PageSize = PageSize ?? RequestSearchCriteria.DefaultPageSize,
            };
        }
    }
}
