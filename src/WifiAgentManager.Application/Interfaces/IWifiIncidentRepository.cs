using WifiAgentManager.Domain.Entities;

namespace WifiAgentManager.Application.Interfaces;

public interface IWifiIncidentRepository
{
    Task<WifiIncident?> GetOpenAsync(
        CancellationToken cancellationToken = default);

    Task AddAsync(
        WifiIncident incident,
        CancellationToken cancellationToken = default);

    Task SaveChangesAsync(
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<WifiIncident>> GetHistoryAsync(
        int take,
        CancellationToken cancellationToken = default);
}