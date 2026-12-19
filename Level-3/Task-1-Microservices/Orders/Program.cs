using System.Collections.Concurrent;
using System.Text.Json;
using RabbitMQ.Client;
using RabbitMQ.Client.Exceptions;
var builder = WebApplication.CreateBuilder(args);
builder.Services.AddHttpClient("catalog", c => {
    c.BaseAddress = new Uri(builder.Configuration["Services:Catalog"] ?? "http://catalog:8080");
    c.Timeout = TimeSpan.FromSeconds(5);
});
builder.Services.AddSingleton<OrderEvents>();
var app = builder.Build();
var orders = new ConcurrentDictionary<Guid, Order>();
app.MapGet("/health", () => Results.Ok());
app.MapGet("/orders/{id:guid}", (Guid id) => orders.TryGetValue(id, out var order) ? Results.Ok(order) : Results.NotFound());
app.MapPost("/orders", async (CreateOrder request, IHttpClientFactory clients, OrderEvents events, CancellationToken ct) => {
    if (request.ProductId <= 0 || request.Quantity is < 1 or > 100)
        return Results.BadRequest(new { error = "Invalid product or quantity" });
    try {
        using var response = await clients.CreateClient("catalog").GetAsync($"/products/{request.ProductId}", ct);
        if (response.StatusCode == System.Net.HttpStatusCode.NotFound) return Results.NotFound();
        if (!response.IsSuccessStatusCode) return Results.StatusCode(503);
        var product = await response.Content.ReadFromJsonAsync<Product>(cancellationToken: ct);
        if (product is null || product.Id != request.ProductId || product.Price < 0) return Results.StatusCode(502);
        var order = new Order(Guid.NewGuid(), product.Id, request.Quantity, product.Price * request.Quantity);
        // This lab keeps orders in memory; no claim of atomic broker/database delivery.
        // Publish first so a known broker failure does not report a successful order.
        try { await events.PublishAsync(order, ct); }
        catch (Exception ex) when (ex is RabbitMQClientException or IOException or TimeoutException)
        {
            return Results.StatusCode(503);
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested) { return Results.StatusCode(503); }
        if (!orders.TryAdd(order.Id, order)) return Results.Conflict();
        return Results.Created($"/orders/{order.Id}", order);
    } catch (HttpRequestException) { return Results.StatusCode(503); }
      catch (System.Text.Json.JsonException) { return Results.StatusCode(502); }
      catch (OperationCanceledException) when (!ct.IsCancellationRequested) { return Results.StatusCode(504); }
});
app.Run();
record CreateOrder(int ProductId, int Quantity);
record Product(int Id, string Name, decimal Price);
record Order(Guid Id, int ProductId, int Quantity, decimal Total);

sealed class OrderEvents(IConfiguration configuration)
{
    internal const string Queue = "codveda.order-created";
    public async Task PublishAsync(Order order, CancellationToken ct)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeout.CancelAfter(TimeSpan.FromSeconds(4));
        var token = timeout.Token;
        var factory = new ConnectionFactory
        {
            HostName = configuration["Broker:Host"] ?? "broker",
            UserName = configuration["Broker:User"] ?? throw new InvalidOperationException("Broker user required"),
            Password = configuration["Broker:Password"] ?? throw new InvalidOperationException("Broker password required"),
            AutomaticRecoveryEnabled = false
        };
        await using var connection = await factory.CreateConnectionAsync(token);
        await using var channel = await connection.CreateChannelAsync(
            new CreateChannelOptions(publisherConfirmationsEnabled: true, publisherConfirmationTrackingEnabled: true), token);
        await channel.QueueDeclareAsync(Queue, durable: true, exclusive: false, autoDelete: false, arguments: null, cancellationToken: token);
        var props = new BasicProperties { Persistent = true, ContentType = "application/json", MessageId = order.Id.ToString() };
        await channel.BasicPublishAsync("", Queue, mandatory: true, basicProperties: props,
            body: JsonSerializer.SerializeToUtf8Bytes(order), cancellationToken: token);
    }
}
