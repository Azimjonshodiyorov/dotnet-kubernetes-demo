using Demo.Application.Common;
using Demo.Worker.Services;
using Microsoft.Extensions.Logging.Abstractions;
using Npgsql;
using Xunit;

namespace Demo.UnitTests.Worker;

public sealed class NotificationWorkerTests
{
    [Fact]
    public async Task Delivery_RetriesOnlyFailedProviders()
    {
        var flaky = new FailOnceSender();
        var healthy = new CountingSender();
        using var db = NpgsqlDataSource.Create("Host=localhost");
        using var worker = new NotificationWorker(db, [flaky, healthy], NullLogger<NotificationWorker>.Instance);
        var delivered = new HashSet<string>();
        var eventId = Guid.NewGuid();

        Assert.False(await worker.DeliverAsync(eventId, delivered, default));
        Assert.Equal(nameof(CountingSender), Assert.Single(delivered));
        Assert.True(await worker.DeliverAsync(eventId, delivered, default));
        Assert.Equal(2, delivered.Count);
        Assert.Equal(2, flaky.Calls);
        Assert.Equal(1, healthy.Calls);
    }

    [Fact]
    public async Task Delivery_CancellationDoesNotSendOrMarkSuccess()
    {
        var sender = new CountingSender();
        using var db = NpgsqlDataSource.Create("Host=localhost");
        using var worker = new NotificationWorker(db, [sender], NullLogger<NotificationWorker>.Instance);
        var delivered = new HashSet<string>();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            worker.DeliverAsync(Guid.NewGuid(), delivered, new CancellationToken(canceled: true)));

        Assert.Empty(delivered);
        Assert.Equal(0, sender.Calls);
    }

    private sealed class FailOnceSender : INotificationSender
    {
        public int Calls { get; private set; }

        public Task SendAsync(string message, CancellationToken cancellationToken) =>
            ++Calls == 1 ? throw new TimeoutException() : Task.CompletedTask;
    }

    private sealed class CountingSender : INotificationSender
    {
        public int Calls { get; private set; }

        public Task SendAsync(string message, CancellationToken cancellationToken)
        {
            Calls++;
            return Task.CompletedTask;
        }
    }
}
