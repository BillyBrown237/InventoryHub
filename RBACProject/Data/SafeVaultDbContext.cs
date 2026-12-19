using Microsoft.EntityFrameworkCore;
using RBACProject.Models;

namespace RBACProject.Data;

public sealed class SafeVaultDbContext(DbContextOptions<SafeVaultDbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<User>(entity =>
        {
            entity.HasKey(user => user.Id);
            entity.Property(user => user.Username).IsRequired().HasMaxLength(50)
                .UseCollation("Latin1_General_100_CI_AS");
            entity.Property(user => user.Email).IsRequired().HasMaxLength(254)
                .UseCollation("Latin1_General_100_CI_AS");
            entity.Property(user => user.PasswordHash).IsRequired().HasMaxLength(512);
            entity.Property(user => user.Role).IsRequired().HasMaxLength(50);
            entity.HasIndex(user => user.Username).IsUnique();
            entity.HasIndex(user => user.Email).IsUnique();
        });
    }

    public IQueryable<User> UsersByUsername(string username) =>
        Users.Where(user => user.Username == username);
}
