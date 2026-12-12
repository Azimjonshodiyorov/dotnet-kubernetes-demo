namespace Demo.Domain;
public sealed record School(Guid Id, string Name, string Region) {
 public static School Create(string name,string region) {
  if(string.IsNullOrWhiteSpace(name)||string.IsNullOrWhiteSpace(region)) throw new ArgumentException("Name and region required");
  return new(Guid.NewGuid(),name.Trim(),region.Trim());
 }
}
