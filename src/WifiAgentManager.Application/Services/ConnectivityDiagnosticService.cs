using WifiAgentManager.Application.Interfaces;
using WifiAgentManager.Application.Models;
using WifiAgentManager.Domain.Entities;

namespace WifiAgentManager.Application.Services;

public class ConnectivityDiagnosticService
{
    private readonly IConnectivityChecker _checker;
    private readonly IConnectivityCheckRepository _repository;

    public ConnectivityDiagnosticService(
        IConnectivityChecker checker,
        IConnectivityCheckRepository repository)
    {
        _checker = checker;
        _repository = repository;
    }

    public async Task<ConnectivityDiagnostic> DiagnoseAndSaveAsync(
        CancellationToken cancellationToken = default)
    {
        var result = await _checker.DiagnoseAsync(cancellationToken);

        var check = new ConnectivityCheck(
            result.ConnectedSsid,
            result.GatewayAddress,
            result.IsGatewayReachable,
            result.IsDnsWorking,
            result.IsInternetAvailable,
            result.Status);

        await _repository.AddAsync(check, cancellationToken);

        return result;
    }

    public Task<IReadOnlyList<ConnectivityCheck>> GetHistoryAsync(
        int take = 50,
        CancellationToken cancellationToken = default)
    {
        return _repository.GetHistoryAsync(take, cancellationToken);
    }
}