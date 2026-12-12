namespace Demo.Application.Features.Schools;

public sealed record SchoolQuery(
    string? Search = null,
    int Page = 1,
    int PageSize = 25,
    bool Descending = false);
