using FluentValidation;

namespace Demo.Application.Features.Schools;

public sealed class CreateSchoolValidator : AbstractValidator<CreateSchool>
{
    public CreateSchoolValidator()
    {
        RuleFor(command => command.Name)
            .NotEmpty()
            .MaximumLength(200);

        RuleFor(command => command.Region)
            .NotEmpty()
            .MaximumLength(100);
    }
}
