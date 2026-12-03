using backend.Hubs;
using backend.Models;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<ApplicationDbContext>(options => 
        options.UseInMemoryDatabase("UserAuthInMemoryApp")
);

builder.Services.AddCors();
builder.Services.AddOutputCache();
builder.Services.AddSignalR();

var app = builder.Build();

app.UseCors(policy =>
    policy.AllowAnyOrigin()
          .AllowAnyMethod()
          .AllowAnyHeader());
app.UseOutputCache();
app.MapHub<ChatHub>("/chathub");
var products = new[]
{
    new ProductResponse(1, "Laptop", 1200.50m, 25, new CategoryResponse(101, "Electronics")),
    new ProductResponse(2, "Headphones", 50.00m, 100, new CategoryResponse(102, "Accessories"))
};

app.MapGet("/api/productlist", () => products)
    .WithName("GetProducts")
    .WithSummary("Get all products")
    .WithDescription("Returns the products currently available in InventoryHub.")
    .Produces<ProductResponse[]>(StatusCodes.Status200OK)
    .CacheOutput(policy => policy.Expire(TimeSpan.FromMinutes(1)));

app.Run();

/// <summary>Represents a product returned by the InventoryHub API.</summary>
public sealed record ProductResponse(
    int Id,
    string Name,
    decimal Price,
    int Stock,
    CategoryResponse Category);

/// <summary>Represents a product category returned by the InventoryHub API.</summary>
public sealed record CategoryResponse(int Id, string Name);
