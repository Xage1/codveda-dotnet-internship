var builder = WebApplication.CreateBuilder(args);
builder.Services.AddHttpClient("catalog", client => {
    client.BaseAddress = new Uri(builder.Configuration["Services:Catalog"] ?? "http://catalog:8080");
    client.Timeout = TimeSpan.FromSeconds(5);
});
builder.Services.AddHttpClient("orders", client => {
    client.BaseAddress = new Uri(builder.Configuration["Services:Orders"] ?? "http://orders:8080");
    client.Timeout = TimeSpan.FromSeconds(8);
});
var app = builder.Build();
app.MapGet("/health", () => Results.Ok());
app.MapGet("/api/products/{id:int}", async (int id, IHttpClientFactory clients, CancellationToken ct) => {
    try {
        using var response = await clients.CreateClient("catalog").GetAsync($"/products/{id}", ct);
        return Results.Content(await response.Content.ReadAsStringAsync(ct), response.Content.Headers.ContentType?.ToString() ?? "application/json", statusCode: (int)response.StatusCode);
    } catch (HttpRequestException) { return Results.StatusCode(503); }
      catch (OperationCanceledException) when (!ct.IsCancellationRequested) { return Results.StatusCode(504); }
});
app.MapPost("/api/orders", async (HttpRequest request, IHttpClientFactory clients, CancellationToken ct) => {
    using var body = new StreamContent(request.Body);
    body.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("application/json");
    return await ForwardOrder(clients, HttpMethod.Post, "/orders", body, ct);
});
app.MapGet("/api/orders/{id:guid}", (Guid id, IHttpClientFactory clients, CancellationToken ct) =>
    ForwardOrder(clients, HttpMethod.Get, $"/orders/{id}", null, ct));
app.Run();
static async Task<IResult> ForwardOrder(IHttpClientFactory clients, HttpMethod method, string path, HttpContent? body, CancellationToken ct) {
    try {
        using var request = new HttpRequestMessage(method, path) { Content = body };
        using var response = await clients.CreateClient("orders").SendAsync(request, ct);
        return Results.Content(await response.Content.ReadAsStringAsync(ct), response.Content.Headers.ContentType?.ToString() ?? "application/json", statusCode: (int)response.StatusCode);
    } catch (HttpRequestException) { return Results.StatusCode(503); }
      catch (OperationCanceledException) when (!ct.IsCancellationRequested) { return Results.StatusCode(504); }
}

