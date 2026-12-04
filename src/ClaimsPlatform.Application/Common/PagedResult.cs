namespace ClaimsPlatform.Application.Common;

/// <summary>A page of results with its paging coordinates and total matching item count.</summary>
public sealed record PagedResult<T>(
    IReadOnlyList<T> Items,
    int Page,
    int PageSize,
    int TotalCount);
