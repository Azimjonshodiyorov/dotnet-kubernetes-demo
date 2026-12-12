using Demo.Application.Common;
using Demo.Domain;

namespace Demo.Application.Features.Schools;

public interface IIdempotentSchoolCreator
{
    Task<Result<School>> CreateAsync(
        string actor,
        string key,
        CreateSchool command,
        CancellationToken cancellationToken);
}
