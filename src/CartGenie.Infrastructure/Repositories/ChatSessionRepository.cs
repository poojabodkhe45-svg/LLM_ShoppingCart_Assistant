using CartGenie.Application.Common.Interfaces;
using CartGenie.Domain.Entities;
using CartGenie.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CartGenie.Infrastructure.Repositories;

public class ChatSessionRepository : IChatSessionRepository
{
    private readonly CartGenieDbContext _dbContext;

    public ChatSessionRepository(CartGenieDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<ChatSession> GetOrCreateBySessionIdAsync(string sessionId, CancellationToken cancellationToken = default)
    {
        var session = await _dbContext.ChatSessions
            .Include(s => s.Messages)
            .FirstOrDefaultAsync(s => s.SessionId == sessionId, cancellationToken);

        if (session is not null) return session;

        session = new ChatSession { SessionId = sessionId };
        _dbContext.ChatSessions.Add(session);
        await _dbContext.SaveChangesAsync(cancellationToken);
        return session;
    }

    public async Task SaveAsync(ChatSession session, CancellationToken cancellationToken = default)
    {
        _dbContext.Update(session);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }
}
