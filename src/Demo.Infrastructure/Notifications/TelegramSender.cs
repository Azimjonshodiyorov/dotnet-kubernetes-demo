using Demo.Application.Common;
using System.Net.Http.Json;
namespace Demo.Infrastructure.Notifications;
// Token faqat secret store/env orqali. Xabar tarkibiga PII, parol yoki stack trace qo'shmang.
public sealed class TelegramSender(HttpClient client,string token,string chatId):INotificationSender {
 public async Task SendAsync(string message,CancellationToken ct){
  using var response=await client.PostAsJsonAsync($"bot{token}/sendMessage",new {chat_id=chatId,text=message},ct);
  if(!response.IsSuccessStatusCode)throw new InvalidOperationException($"Notification failed ({(int)response.StatusCode})");
 }
}
