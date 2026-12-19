using System.Collections.Concurrent;
using System.Text.Json;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddSingleton<ConcurrentDictionary<Guid, OrderCreated>>();
builder.Services.AddHostedService<OrderConsumer>();
var app = builder.Build();
app.MapGet("/health", () => Results.Ok());
app.MapGet("/notifications/{id:guid}", (Guid id, ConcurrentDictionary<Guid, OrderCreated> receipts) =>
    receipts.TryGetValue(id, out var receipt) ? Results.Ok(receipt) : Results.NotFound());
app.Run();

record OrderCreated(Guid Id, int ProductId, int Quantity, decimal Total);

sealed class OrderConsumer(IConfiguration configuration, ConcurrentDictionary<Guid, OrderCreated> receipts,
    ILogger<OrderConsumer> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var factory = new ConnectionFactory
        {
            HostName = configuration["Broker:Host"] ?? "broker",
            UserName = configuration["Broker:User"] ?? throw new InvalidOperationException("Broker user required"),
            Password = configuration["Broker:Password"] ?? throw new InvalidOperationException("Broker password required"),
            AutomaticRecoveryEnabled = false
        };
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await using var connection = await factory.CreateConnectionAsync(stoppingToken);
                await using var channel = await connection.CreateChannelAsync(cancellationToken: stoppingToken);
                const string queue = "codveda.order-created";
                await channel.QueueDeclareAsync(queue, durable: true, exclusive: false, autoDelete: false, arguments: null, cancellationToken: stoppingToken);
                await channel.BasicQosAsync(0, 8, false, stoppingToken);
                var consumer = new AsyncEventingBasicConsumer(channel);
                consumer.ReceivedAsync += async (_, delivery) =>
                {
                    try
                    {
                        var order = JsonSerializer.Deserialize<OrderCreated>(delivery.Body.Span);
                        if (order is null || order.Id == Guid.Empty || order.Quantity < 1 || order.Total < 0)
                        {
                            await channel.BasicNackAsync(delivery.DeliveryTag, multiple: false, requeue: false);
                            return;
                        }
                        receipts.TryAdd(order.Id, order); // duplicate deliveries are harmless within this process
                        logger.LogInformation("Processed order event {OrderId}", order.Id);
                    }
                    catch (JsonException)
                    {
                        await channel.BasicNackAsync(delivery.DeliveryTag, multiple: false, requeue: false);
                        return;
                    }
                    await channel.BasicAckAsync(delivery.DeliveryTag, multiple: false);
                };
                await channel.BasicConsumeAsync(queue, autoAck: false, consumer: consumer, cancellationToken: stoppingToken);
                while (channel.IsOpen && !stoppingToken.IsCancellationRequested)
                    await Task.Delay(500, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
            catch (Exception ex)
            {
                logger.LogWarning("Broker unavailable ({ErrorType}); reconnecting", ex.GetType().Name);
                try { await Task.Delay(2000, stoppingToken); }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
            }
        }
    }
}
