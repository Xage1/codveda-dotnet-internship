var builder = WebApplication.CreateBuilder(args);
builder.Services.AddHttpClient("catalog", client => {
    client.BaseAddress = new Uri(builder.Configuration["Services:Catalog"] ?? "http://catalog:8080");
    client.Timeout = TimeSpan.FromSeconds(5);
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
app.Run();
