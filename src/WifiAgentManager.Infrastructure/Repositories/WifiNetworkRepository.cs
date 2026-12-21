using Microsoft.EntityFrameworkCore;
using WifiAgentManager.Application.Interfaces;
using WifiAgentManager.Domain.Entities;
using WifiAgentManager.Infrastructure.Persistence;

namespace WifiAgentManager.Infrastructure.Repositories;

public class WifiNetworkRepository : IWifiNetworkRepository
{
    private readonly WifiAgentDbContext _context;

    public WifiNetworkRepository(WifiAgentDbContext context)
    {
        _context = context;
    }

    public async Task<IReadOnlyList<WifiNetwork>> GetAllAsync(
        CancellationToken cancellationToken = default)
    {
        return await _context.WifiNetworks
            .AsNoTracking()
            .OrderBy(x => x.Priority)
            .ToListAsync(cancellationToken);
    }

    public async Task AddAsync(
        WifiNetwork network,
        CancellationToken cancellationToken = default)
    {
        await _context.WifiNetworks.AddAsync(
            network,
            cancellationToken);

        await _context.SaveChangesAsync(cancellationToken);
    }
}