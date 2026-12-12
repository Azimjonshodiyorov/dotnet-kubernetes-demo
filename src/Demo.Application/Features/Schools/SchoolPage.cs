using Demo.Domain;

namespace Demo.Application.Features.Schools;

public sealed record SchoolPage(
    IReadOnlyList<School> Items,
    int Page,
    int PageSize,
    bool HasMore);
