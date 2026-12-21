using WifiAgentManager.Domain.Entities;

namespace WifiAgentManager.Application.Interfaces;

public interface IWifiNetworkRepository
{
    Task<IReadOnlyList<WifiNetwork>> GetAllAsync(
        CancellationToken cancellationToken = default);

    Task AddAsync(
        WifiNetwork network,
        CancellationToken cancellationToken = default);
}