using WifiAgentManager.Application.Interfaces;
using WifiAgentManager.Domain.Entities;
using WifiAgentManager.Domain.Enums;

namespace WifiAgentManager.Application.Services;

public class WifiNetworkService
{
    private readonly IWifiNetworkRepository _repository;

    public WifiNetworkService(IWifiNetworkRepository repository)
    {
        _repository = repository;
    }

    public Task<IReadOnlyList<WifiNetwork>> GetAllAsync(
        CancellationToken cancellationToken = default)
    {
        return _repository.GetAllAsync(cancellationToken);
    }

    public async Task InitializeDefaultsAsync(
        CancellationToken cancellationToken = default)
    {
        var existingNetworks = await _repository.GetAllAsync(
            cancellationToken);

        var networks = new List<WifiNetwork>
        {
            new("Wi-Fi SOLA", "Router 1", "Proveedor 1",
                WifiBand.GHz2_4, 1),

            new("Wi-Fi SOLA_5G", "Router 1", "Proveedor 1",
                WifiBand.GHz5, 2),

            new("Madereraelcachorro", "Router 2", "Proveedor 2",
                WifiBand.Unknown, 3)
        };

        foreach (var network in networks)
        {
            var alreadyExists = existingNetworks.Any(
                x => x.Ssid.Equals(
                    network.Ssid,
                    StringComparison.OrdinalIgnoreCase));

            if (!alreadyExists)
            {
                await _repository.AddAsync(
                    network,
                    cancellationToken);
            }
        }
    }
}