using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using RBACProject.Data;
using RBACProject.Models;
using RBACProject.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddOpenApi();
if (builder.Environment.IsDevelopment())
{
    builder.Services.AddDbContext<SafeVaultDbContext>(options =>
        options.UseInMemoryDatabase("SafeVault"));
}
else
{
    var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
    if (string.IsNullOrWhiteSpace(connectionString))
    {
        throw new InvalidOperationException(
            "Configure the ConnectionStrings:DefaultConnection setting before running outside Development.");
    }

    builder.Services.AddDbContext<SafeVaultDbContext>(options => options.UseSqlServer(connectionString));
}
builder.Services.AddScoped<IPasswordHasher<User>, PasswordHasher<User>>();

var jwtSettings = builder.Configuration.GetSection("JwtSettings");

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = jwtSettings["Issuer"],
            ValidAudience = jwtSettings["Audience"],
            IssuerSigningKey = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(jwtSettings["SecretKey"]!))
        };
    });

builder.Services.AddAuthorization();
builder.Services.AddSingleton<TokenService>();

var app = builder.Build();

await using (var scope = app.Services.CreateAsyncScope())
{
    var database = scope.ServiceProvider.GetRequiredService<SafeVaultDbContext>();
    await database.Database.EnsureCreatedAsync();

    if (app.Environment.IsDevelopment() && !await database.Users.AnyAsync())
    {
        var passwordHasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher<User>>();
        foreach (var (username, email, password, role) in new[]
                 {
                     ("admin", "admin@example.test", "admin123", "Admin"),
                     ("user", "user@example.test", "user123", "User")
                 })
        {
            var user = new User { Username = username, Email = email, Role = role };
            user.PasswordHash = passwordHasher.HashPassword(user, password);
            database.Users.Add(user);
        }

        await database.SaveChangesAsync();
    }
}
 
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();
