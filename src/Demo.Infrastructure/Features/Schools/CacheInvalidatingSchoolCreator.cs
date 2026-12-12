using Demo.Application.Common;
using Demo.Application.Features.Schools;
using Demo.Domain;

namespace Demo.Infrastructure;

internal sealed class CacheInvalidatingSchoolCreator(
    IIdempotentSchoolCreator inner, CachedSchools cache) : IIdempotentSchoolCreator
{
    public async Task<Result<School>> CreateAsync(
        string actor, string key, CreateSchool command, CancellationToken cancellationToken)
    {
        var result = await inner.CreateAsync(actor, key, command, cancellationToken);
        if (result.IsSuccess)
            await cache.InvalidateAsync();
        return result;
    }
}
