using Demo.Domain;
namespace Demo.Application;

// Application tashqi texnologiyalarni bilmaydi: faqat port (interface) orqali ishlaydi.
public interface ISchoolRepository {
 Task<IReadOnlyList<School>> List(CancellationToken ct);
 Task Add(School school,CancellationToken ct);
}
public sealed class Schools(ISchoolRepository repo) {
 public Task<IReadOnlyList<School>> List(CancellationToken ct)=>repo.List(ct);
 public async Task<School> Create(string name,string region,CancellationToken ct) {
  var school=School.Create(name,region); // Domain validatsiyasi
  await repo.Add(school,ct); // Persistence maktab va outbox hodisasini bir transactionda saqlaydi.
  return school;
 }
}
