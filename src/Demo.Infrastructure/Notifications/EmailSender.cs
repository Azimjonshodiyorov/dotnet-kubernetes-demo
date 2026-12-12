using System.Net;
using System.Net.Mail;
using Demo.Application.Common;

namespace Demo.Infrastructure.Notifications;

public sealed class EmailSender : INotificationSender
{
    private readonly string _host;
    private readonly int _port;
    private readonly string _username;
    private readonly string _password;
    private readonly string _recipient;

    public EmailSender(string host, int port, string username, string password, string recipient)
    {
        _host = host;
        _port = port;
        _username = username;
        _password = password;
        _recipient = recipient;
    }

    public async Task SendAsync(string message, CancellationToken cancellationToken)
    {
        using var client = new SmtpClient(_host, _port)
        {
            EnableSsl = true,
            Credentials = new NetworkCredential(_username, _password)
        };

        using var mail = new MailMessage(_username, _recipient)
        {
            Subject = "Demo system notification",
            Body = message
        };

        await client.SendMailAsync(mail, cancellationToken);
    }
}
