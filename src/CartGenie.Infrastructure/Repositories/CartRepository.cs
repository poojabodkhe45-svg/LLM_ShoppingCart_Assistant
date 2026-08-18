using CartGenie.Application.Common.Interfaces;
using CartGenie.Domain.Entities;
using CartGenie.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CartGenie.Infrastructure.Repositories;

public class CartRepository : ICartRepository
{
    private readonly CartGenieDbContext _dbContext;

    public CartRepository(CartGenieDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<Cart> GetOrCreateBySessionIdAsync(string sessionId, CancellationToken cancellationToken = default)
    {
        var cart = await _dbContext.Carts
            .Include(c => c.Items)
            .FirstOrDefaultAsync(c => c.SessionId == sessionId, cancellationToken);

        if (cart is not null) return cart;

        cart = new Cart { SessionId = sessionId };
        _dbContext.Carts.Add(cart);
        await _dbContext.SaveChangesAsync(cancellationToken);
        return cart;
    }

    public async Task SaveAsync(Cart cart, CancellationToken cancellationToken = default)
    {
        _dbContext.Update(cart);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }
}
