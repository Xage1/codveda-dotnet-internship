using System.Collections.Concurrent;
var builder = WebApplication.CreateBuilder(args);
builder.Services.AddHttpClient("catalog", c => {
    c.BaseAddress = new Uri(builder.Configuration["Services:Catalog"] ?? "http://catalog:8080");
    c.Timeout = TimeSpan.FromSeconds(5);
});
var app = builder.Build();
var orders = new ConcurrentDictionary<Guid, Order>();
app.MapGet("/health", () => Results.Ok());
app.MapGet("/orders/{id:guid}", (Guid id) => orders.TryGetValue(id, out var order) ? Results.Ok(order) : Results.NotFound());
app.MapPost("/orders", async (CreateOrder request, IHttpClientFactory clients, CancellationToken ct) => {
    if (request.ProductId <= 0 || request.Quantity is < 1 or > 100)
        return Results.BadRequest(new { error = "Invalid product or quantity" });
    try {
        using var response = await clients.CreateClient("catalog").GetAsync($"/products/{request.ProductId}", ct);
        if (response.StatusCode == System.Net.HttpStatusCode.NotFound) return Results.NotFound();
        if (!response.IsSuccessStatusCode) return Results.StatusCode(503);
        var product = await response.Content.ReadFromJsonAsync<Product>(cancellationToken: ct);
        if (product is null || product.Id != request.ProductId || product.Price < 0) return Results.StatusCode(502);
        var order = new Order(Guid.NewGuid(), product.Id, request.Quantity, product.Price * request.Quantity);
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
