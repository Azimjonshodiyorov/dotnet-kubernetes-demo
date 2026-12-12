using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Http.Resilience;
namespace Demo.Infrastructure.Http;
// Faqat idempotent GET/HEAD uchun retry. POST retry duplicate yaratishi mumkin.
public static class ResilienceExtensions {
 public static IHttpClientBuilder AddExternalReadClient(this IServiceCollection services,Uri baseAddress){
  var builder=services.AddHttpClient("ExternalRead",c=>c.BaseAddress=baseAddress);
  builder.AddStandardResilienceHandler(o=>{
   o.Retry.DisableForUnsafeHttpMethods();
   o.Retry.MaxRetryAttempts=2;
   o.AttemptTimeout.Timeout=TimeSpan.FromSeconds(3);
   o.TotalRequestTimeout.Timeout=TimeSpan.FromSeconds(12);
  });
  return builder;
 }
}
