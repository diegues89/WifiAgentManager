using Microsoft.EntityFrameworkCore;
using WifiAgentManager.Application.Interfaces;
using WifiAgentManager.Domain.Entities;
using WifiAgentManager.Infrastructure.Persistence;

namespace WifiAgentManager.Infrastructure.Repositories;

public class ConnectivityCheckRepository : IConnectivityCheckRepository
{
    private readonly WifiAgentDbContext _context;

    public ConnectivityCheckRepository(WifiAgentDbContext context)
    {
        _context = context;
    }

    public async Task AddAsync(
        ConnectivityCheck check,
        CancellationToken cancellationToken = default)
    {
        await _context.ConnectivityChecks.AddAsync(
            check, cancellationToken);

        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<ConnectivityCheck>> GetHistoryAsync(
        int take,
        CancellationToken cancellationToken = default)
    {
        return await _context.ConnectivityChecks
            .AsNoTracking()
            .OrderByDescending(x => x.CheckedAtUtc)
            .Take(take)
            .ToListAsync(cancellationToken);
    }
}