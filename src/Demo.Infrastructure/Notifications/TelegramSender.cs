using System.Net.Http.Json;
using Demo.Application.Common;

namespace Demo.Infrastructure.Notifications;

public sealed class TelegramSender : INotificationSender
{
    private readonly HttpClient _client;
    private readonly string _token;
    private readonly string _chatId;

    public TelegramSender(HttpClient client, string token, string chatId)
    {
        _client = client;
        _token = token;
        _chatId = chatId;
    }

    public async Task SendAsync(string message, CancellationToken cancellationToken)
    {
        // Token secret orqali beriladi. URL va maxfiy xabarlarni loglamang.
        var request = new
        {
            chat_id = _chatId,
            text = message
        };

        using var response = await _client.PostAsJsonAsync(
            $"bot{_token}/sendMessage",
            request,
            cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            throw new InvalidOperationException(
                $"Notification failed ({(int)response.StatusCode}).");
        }
    }
}
