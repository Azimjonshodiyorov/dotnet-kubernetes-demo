var builder=Host.CreateApplicationBuilder(args);
builder.Services.AddHostedService<HeartbeatWorker>();
await builder.Build().RunAsync();
sealed class HeartbeatWorker(ILogger<HeartbeatWorker> logger):BackgroundService {
 protected override async Task ExecuteAsync(CancellationToken ct){
 using var timer=new PeriodicTimer(TimeSpan.FromSeconds(30));
 while(await timer.WaitForNextTickAsync(ct))logger.LogInformation("Worker heartbeat {Utc}",DateTime.UtcNow);
 }
}
