var app = WebApplication.CreateBuilder(args).Build();
app.MapGet("/health", () => Results.Ok());
app.MapGet("/products/{id:int}", (int id) => id == 1 ? Results.Ok(new Product(1, "Equipment", 1250m)) : Results.NotFound());
app.Run();
record Product(int Id, string Name, decimal Price);
