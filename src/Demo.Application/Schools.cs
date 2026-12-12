using Demo.Domain;
using Demo.Application.Common;
using Demo.Application.Features.Schools;
using FluentValidation;
namespace Demo.Application;
public interface ISchoolRepository {
 Task<IReadOnlyList<School>> List(CancellationToken ct);
 Task Add(School school,CancellationToken ct);
}
public sealed class Schools(ISchoolRepository repo,IValidator<CreateSchool> validator) {
 public Task<IReadOnlyList<School>> List(CancellationToken ct)=>repo.List(ct);
 public async Task<Result<School>> Create(CreateSchool command,CancellationToken ct){
  var validation=await validator.ValidateAsync(command,ct);
  if(!validation.IsValid)return Result<School>.Failure("validation",string.Join("; ",validation.Errors.Select(e=>e.ErrorMessage)));
  var school=School.Create(command.Name,command.Region);
  await repo.Add(school,ct);
  return Result<School>.Success(school);
 }
}
