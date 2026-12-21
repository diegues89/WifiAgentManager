using WifiAgentManager.Domain.Entities;

namespace WifiAgentManager.Application.Interfaces;

public interface IConnectivityCheckRepository
{
    Task AddAsync(
        ConnectivityCheck check,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ConnectivityCheck>> GetHistoryAsync(
        int take,
        CancellationToken cancellationToken = default);
}