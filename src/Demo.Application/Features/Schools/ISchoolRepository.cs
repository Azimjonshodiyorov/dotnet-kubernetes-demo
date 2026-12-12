using Demo.Domain;

namespace Demo.Application;

/// <summary>
/// Application qatlamining persistence bilan ishlash contracti.
/// </summary>
public interface ISchoolRepository
{
    Task<IReadOnlyList<School>> List(CancellationToken cancellationToken);

    Task Add(School school, CancellationToken cancellationToken);
}
