using WifiAgentManager.Application.Models;

namespace WifiAgentManager.Application.Interfaces;

public interface IWifiConnectionProvider
{
    Task<WifiConnectionInfo> GetConnectionAsync(
        CancellationToken cancellationToken = default);
}