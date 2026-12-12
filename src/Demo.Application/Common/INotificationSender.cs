namespace Demo.Application.Common;

public interface INotificationSender
{
    Task SendAsync(string message, CancellationToken cancellationToken);
}
