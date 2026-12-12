namespace Demo.Application.Common;
// Provider port: Application Telegram yoki HTTP tafsilotlarini bilmaydi.
public interface INotificationSender {
 Task SendAsync(string message,CancellationToken ct);
}
