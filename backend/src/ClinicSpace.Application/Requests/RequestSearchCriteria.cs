using ClinicSpace.Domain.Requests;

namespace ClinicSpace.Application.Requests;

public enum RequestSortField
{
    Submitted,
    Start,
    Requester,
    Status,
}

public sealed record RequestSearchCriteria
{
    public const int DefaultPageSize = 20;
    public const int MaxPageSize = 100;

    public RequestStatus? Status { get; init; }

    /// <summary>Free text matched against reference, requester, cost code and location names.</summary>
    public string? Search { get; init; }

    public RequestSortField SortBy { get; init; } = RequestSortField.Submitted;
    public bool Descending { get; init; } = true;
    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = DefaultPageSize;

    /// <summary>Clamps paging values and trims search text so repositories can trust the input.</summary>
    public RequestSearchCriteria Normalise() => this with
    {
        Search = string.IsNullOrWhiteSpace(Search) ? null : Search.Trim(),
        Page = Math.Max(1, Page),
        PageSize = Math.Clamp(PageSize, 1, MaxPageSize),
    };

    /// <summary>
    /// If the search text looks like a request reference (e.g. "CSR-000012" or "12"),
    /// returns the numeric id so it can be matched exactly.
    /// </summary>
    public int? ReferenceId()
    {
        if (Search is null)
        {
            return null;
        }

        var text = Search.StartsWith("CSR-", StringComparison.OrdinalIgnoreCase) ? Search[4..] : Search;
        return int.TryParse(text, out var id) && id > 0 ? id : null;
    }
}
