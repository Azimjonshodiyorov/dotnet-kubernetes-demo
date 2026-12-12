using Npgsql;
using RabbitMQ.Client;
using System.Text;
var builder=Host.CreateApplicationBuilder(args);
builder.Services.AddSingleton(_=>NpgsqlDataSource.Create(builder.Configuration.GetConnectionString("Postgres") ?? throw new InvalidOperationException("Postgres required")));
builder.Services.AddSingleton(new ConnectionFactory { Uri=new Uri(builder.Configuration["RabbitMQ:Uri"] ?? throw new InvalidOperationException("RabbitMQ URI required")), AutomaticRecoveryEnabled=false });
builder.Services.AddHostedService<OutboxWorker>();
await builder.Build().RunAsync();

// Publisher confirms + row lock: bir nechta worker bir eventni bir vaqtda olmaydi.
// DB commitdan oldin crash bo'lsa, event qayta yuborilishi mumkin (at-least-once).
sealed class OutboxWorker(NpgsqlDataSource db,ConnectionFactory factory,ILogger<OutboxWorker> log):BackgroundService {
 const string Queue="demo.school.created";
 protected override async Task ExecuteAsync(CancellationToken ct){
  while(!ct.IsCancellationRequested){
   try {
    using var connection=factory.CreateConnection();
    using var channel=connection.CreateModel();
    channel.QueueDeclare(Queue,true,false,false,null);
    channel.ConfirmSelect();
    while(!ct.IsCancellationRequested){
     await Publish(channel,ct);
     await Consume(channel,ct);
     await Task.Delay(TimeSpan.FromSeconds(2),ct);
    }
   } catch(OperationCanceledException) when(ct.IsCancellationRequested){break;}
   catch(Exception e){log.LogWarning(e,"Outbox worker reconnecting");await Task.Delay(TimeSpan.FromSeconds(5),ct);}
  }
 }
 async Task Publish(IModel channel,CancellationToken ct){
  await using var conn=await db.OpenConnectionAsync(ct);
  await using var tx=await conn.BeginTransactionAsync(ct);
  await using var select=new NpgsqlCommand("SELECT id,payload::text FROM outbox WHERE sent_at IS NULL ORDER BY created_at,id LIMIT 1 FOR UPDATE SKIP LOCKED",conn,tx);
  Guid id;string payload;
  await using(var r=await select.ExecuteReaderAsync(ct)){
   if(!await r.ReadAsync(ct)){await r.CloseAsync();await tx.CommitAsync(ct);return;}
   id=r.GetGuid(0);payload=r.GetString(1);
  }
  var props=channel.CreateBasicProperties();props.Persistent=true;props.MessageId=id.ToString();
  channel.BasicPublish("",Queue,false,props,Encoding.UTF8.GetBytes(payload));
  channel.WaitForConfirmsOrDie(TimeSpan.FromSeconds(5));
  await using var update=new NpgsqlCommand("UPDATE outbox SET sent_at=now(),attempts=attempts+1 WHERE id=$1",conn,tx);
  update.Parameters.AddWithValue(id);await update.ExecuteNonQueryAsync(ct);await tx.CommitAsync(ct);
 }
 async Task Consume(IModel channel,CancellationToken ct){
  var msg=channel.BasicGet(Queue,false);
  if(msg is null)return;
  if(!Guid.TryParse(msg.BasicProperties.MessageId,out var id)){channel.BasicReject(msg.DeliveryTag,false);return;}
  // DB idempotency: takror kelgan event bir marta yoziladi. ACK faqat DB commitdan keyin.
  await using var cmd=db.CreateCommand("INSERT INTO processed_events(id,payload) VALUES ($1,CAST($2 AS jsonb)) ON CONFLICT DO NOTHING");
  cmd.Parameters.AddWithValue(id);cmd.Parameters.AddWithValue(Encoding.UTF8.GetString(msg.Body.Span));
  await cmd.ExecuteNonQueryAsync(ct);
  channel.BasicAck(msg.DeliveryTag,false);
 }
}
