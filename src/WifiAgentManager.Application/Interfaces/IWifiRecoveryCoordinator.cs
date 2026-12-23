using WifiAgentManager.Application.Models;

namespace WifiAgentManager.Application.Interfaces;

public interface IWifiRecoveryCoordinator
{
    Task<WifiRecoveryReport> RecoverAsync(
        CancellationToken cancellationToken = default);
}