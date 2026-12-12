namespace Demo.Application.Features.Schools;

public interface ISchoolReadService
{
    Task<SchoolPage> QueryAsync(SchoolQuery query, CancellationToken cancellationToken);
}
