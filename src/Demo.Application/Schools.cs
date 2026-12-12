using Demo.Application.Common;
using Demo.Application.Features.Schools;
using Demo.Domain;
using FluentValidation;

namespace Demo.Application;

public sealed class Schools
{
    private readonly ISchoolRepository _repository;
    private readonly IValidator<CreateSchool> _validator;

    public Schools(
        ISchoolRepository repository,
        IValidator<CreateSchool> validator)
    {
        _repository = repository;
        _validator = validator;
    }

    public Task<IReadOnlyList<School>> List(CancellationToken cancellationToken)
    {
        return _repository.List(cancellationToken);
    }

    public async Task<Result<School>> Create(
        CreateSchool command,
        CancellationToken cancellationToken)
    {
        var validation = await _validator.ValidateAsync(command, cancellationToken);

        if (!validation.IsValid)
        {
            var message = string.Join(
                "; ",
                validation.Errors.Select(error => error.ErrorMessage));

            return Result<School>.Failure("validation", message);
        }

        var school = School.Create(command.Name, command.Region);

        await _repository.Add(school, cancellationToken);

        return Result<School>.Success(school);
    }
}
