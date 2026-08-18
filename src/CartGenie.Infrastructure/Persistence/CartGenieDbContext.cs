using CartGenie.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace CartGenie.Infrastructure.Persistence;

public class CartGenieDbContext : DbContext
{
    public CartGenieDbContext(DbContextOptions<CartGenieDbContext> options) : base(options)
    {
    }

    public DbSet<Product> Products => Set<Product>();
    public DbSet<Cart> Carts => Set<Cart>();
    public DbSet<CartItem> CartItems => Set<CartItem>();
    public DbSet<ChatSession> ChatSessions => Set<ChatSession>();
    public DbSet<ChatMessage> ChatMessages => Set<ChatMessage>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<OrderItem> OrderItems => Set<OrderItem>();
    public DbSet<InventorySyncConfig> InventorySyncConfigs => Set<InventorySyncConfig>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(CartGenieDbContext).Assembly);
        base.OnModelCreating(modelBuilder);
    }
}
