using FluentValidation;
namespace Demo.Application.Features.Schools;
// Transportdan mustaqil command va validator; boshqa use-case ham ishlata oladi.
public sealed record CreateSchool(string Name,string Region);
public sealed class CreateSchoolValidator:AbstractValidator<CreateSchool>{
 public CreateSchoolValidator(){
  RuleFor(x=>x.Name).NotEmpty().MaximumLength(200);
  RuleFor(x=>x.Region).NotEmpty().MaximumLength(100);
 }
}
