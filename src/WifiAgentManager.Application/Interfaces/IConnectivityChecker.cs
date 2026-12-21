using WifiAgentManager.Application.Models;

namespace WifiAgentManager.Application.Interfaces;

public interface IConnectivityChecker
{
    Task<ConnectivityDiagnostic> DiagnoseAsync(
        CancellationToken cancellationToken = default);
}