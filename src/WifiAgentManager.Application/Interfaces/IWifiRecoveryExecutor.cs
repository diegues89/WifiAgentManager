using WifiAgentManager.Application.Models;
using WifiAgentManager.Domain.Enums;

namespace WifiAgentManager.Application.Interfaces;

public interface IWifiRecoveryExecutor
{
    Task<RecoveryActionResult> ExecuteAsync(
        RecoveryActionType action,
        string? targetSsid = null,
        CancellationToken cancellationToken = default);
}