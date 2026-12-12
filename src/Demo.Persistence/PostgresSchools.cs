using Demo.Domain;
using Demo.Application;
using Npgsql;
using System.Text.Json;
namespace Demo.Persistence;

// NpgsqlDataSource singleton bo'lib connection poolingni boshqaradi.
public sealed class PostgresSchools(NpgsqlDataSource db):ISchoolRepository {
 public async Task<IReadOnlyList<School>> List(CancellationToken ct) {
  await using var cmd=db.CreateCommand("SELECT id,name,region FROM schools ORDER BY name,id");
  await using var r=await cmd.ExecuteReaderAsync(ct);
  var items=new List<School>();
  while(await r.ReadAsync(ct)) items.Add(new(r.GetGuid(0),r.GetString(1),r.GetString(2)));
  return items;
 }
 public async Task Add(School s,CancellationToken ct) {
  // Transactional Outbox: DB commit va event yaratish atomar bo'ladi.
  await using var connection=await db.OpenConnectionAsync(ct);
  await using var tx=await connection.BeginTransactionAsync(ct);
  await using var cmd=new NpgsqlCommand("INSERT INTO schools(id,name,region) VALUES ($1,$2,$3)",connection,tx);
  cmd.Parameters.AddWithValue(s.Id);cmd.Parameters.AddWithValue(s.Name);cmd.Parameters.AddWithValue(s.Region);
  await cmd.ExecuteNonQueryAsync(ct);
  await using var ev=new NpgsqlCommand("INSERT INTO outbox(id,payload) VALUES ($1,CAST($2 AS jsonb))",connection,tx);
  ev.Parameters.AddWithValue(Guid.NewGuid());ev.Parameters.AddWithValue(JsonSerializer.Serialize(s));
  await ev.ExecuteNonQueryAsync(ct);
  await tx.CommitAsync(ct);
 }
}
