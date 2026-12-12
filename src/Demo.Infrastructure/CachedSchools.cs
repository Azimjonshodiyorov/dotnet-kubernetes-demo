using Demo.Application;
using Demo.Domain;
using StackExchange.Redis;
using System.Text.Json;
namespace Demo.Infrastructure;

// Cache-aside: Redis ishlamasa ham asosiy PostgreSQL yo'li ishlaydi.
public sealed class CachedSchools(ISchoolRepository inner,IConnectionMultiplexer redis):ISchoolRepository {
 const string Key="demo:schools:v1";
 public async Task<IReadOnlyList<School>> List(CancellationToken ct) {
  var cache=redis.GetDatabase();
  try {
   var value=await cache.StringGetAsync(Key);
   if(value.HasValue) return JsonSerializer.Deserialize<List<School>>(value.ToString())!;
  } catch(RedisException) { /* Cache ixtiyoriy: DB fallback. */ }
  var rows=await inner.List(ct);
  try {await cache.StringSetAsync(Key,JsonSerializer.Serialize(rows),TimeSpan.FromSeconds(30));}
  catch(RedisException) { }
  return rows;
 }
 public async Task Add(School school,CancellationToken ct) {
  await inner.Add(school,ct);
  try {await redis.GetDatabase().KeyDeleteAsync(Key);} catch(RedisException) { }
 }
}
