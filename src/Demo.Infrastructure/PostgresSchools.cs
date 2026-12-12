using Demo.Domain;
using Demo.Application;
using Npgsql;
namespace Demo.Infrastructure;
public sealed class PostgresSchools(NpgsqlDataSource db):ISchoolRepository {
 public async Task<IReadOnlyList<School>> List(CancellationToken ct) {
  await using var cmd=db.CreateCommand("SELECT id,name,region FROM schools ORDER BY name,id");
  await using var r=await cmd.ExecuteReaderAsync(ct); var items=new List<School>();
  while(await r.ReadAsync(ct)) items.Add(new(r.GetGuid(0),r.GetString(1),r.GetString(2))); return items;
 }
 public async Task Add(School s,CancellationToken ct) {
  await using var cmd=db.CreateCommand("INSERT INTO schools(id,name,region) VALUES ($1,$2,$3)");
  cmd.Parameters.AddWithValue(s.Id);cmd.Parameters.AddWithValue(s.Name);cmd.Parameters.AddWithValue(s.Region);
  await cmd.ExecuteNonQueryAsync(ct);
 }
}
