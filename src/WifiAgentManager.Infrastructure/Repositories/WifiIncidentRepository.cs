using Microsoft.EntityFrameworkCore;
using WifiAgentManager.Application.Interfaces;
using WifiAgentManager.Domain.Entities;
using WifiAgentManager.Infrastructure.Persistence;

namespace WifiAgentManager.Infrastructure.Repositories;

public class WifiIncidentRepository : IWifiIncidentRepository
{
    private readonly WifiAgentDbContext _context;

    public WifiIncidentRepository(WifiAgentDbContext context)
    {
        _context = context;
    }

    public Task<WifiIncident?> GetOpenAsync(
        CancellationToken cancellationToken = default)
    {
        return _context.WifiIncidents
            .FirstOrDefaultAsync(
                x => !x.IsResolved,
                cancellationToken);
    }

    public async Task AddAsync(
        WifiIncident incident,
        CancellationToken cancellationToken = default)
    {
        await _context.WifiIncidents.AddAsync(
            incident, cancellationToken);

        await _context.SaveChangesAsync(cancellationToken);
    }

    public Task SaveChangesAsync(
        CancellationToken cancellationToken = default)
    {
        return _context.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<WifiIncident>> GetHistoryAsync(
        int take,
        CancellationToken cancellationToken = default)
    {
        return await _context.WifiIncidents
            .AsNoTracking()
            .OrderByDescending(x => x.StartedAtUtc)
            .Take(take)
            .ToListAsync(cancellationToken);
    }
}