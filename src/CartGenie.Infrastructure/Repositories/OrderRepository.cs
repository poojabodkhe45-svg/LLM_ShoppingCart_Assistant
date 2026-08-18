using CartGenie.Application.Common.Interfaces;
using CartGenie.Domain.Entities;
using CartGenie.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CartGenie.Infrastructure.Repositories;

public class OrderRepository : IOrderRepository
{
    private readonly CartGenieDbContext _dbContext;

    public OrderRepository(CartGenieDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<Order?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        return await _dbContext.Orders
            .Include(o => o.Items)
            .FirstOrDefaultAsync(o => o.Id == id, cancellationToken);
    }

    public async Task<IReadOnlyList<Order>> GetBySessionIdAsync(string sessionId, CancellationToken cancellationToken = default)
    {
        return await _dbContext.Orders
            .Include(o => o.Items)
            .Where(o => o.SessionId == sessionId)
            .OrderByDescending(o => o.CreatedAtUtc)
            .ToListAsync(cancellationToken);
    }

    public async Task SaveAsync(Order order, CancellationToken cancellationToken = default)
    {
        var existing = await _dbContext.Orders.AnyAsync(o => o.Id == order.Id, cancellationToken);
        if (!existing)
        {
            _dbContext.Orders.Add(order);
        }
        else
        {
            _dbContext.Orders.Update(order);
        }

        await _dbContext.SaveChangesAsync(cancellationToken);
    }
}
