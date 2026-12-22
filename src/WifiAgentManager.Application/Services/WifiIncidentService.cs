using WifiAgentManager.Application.Interfaces;
using WifiAgentManager.Application.Models;
using WifiAgentManager.Domain.Entities;

namespace WifiAgentManager.Application.Services;

public class WifiIncidentService
{
    private readonly IWifiIncidentRepository _repository;

    public WifiIncidentService(IWifiIncidentRepository repository)
    {
        _repository = repository;
    }

    public async Task ProcessDiagnosticAsync(
        ConnectivityDiagnostic diagnostic,
        CancellationToken cancellationToken = default)
    {
        var incident = await _repository.GetOpenAsync(cancellationToken);

        var hasFailure =
            !diagnostic.IsWifiConnected ||
            diagnostic.IsInternetAvailable == false;

        if (hasFailure)
        {
            if (incident is null)
            {
                incident = new WifiIncident(
                    diagnostic.ConnectedSsid,
                    diagnostic.Status);

                await _repository.AddAsync(
                    incident, cancellationToken);
            }
            else
            {
                incident.RegisterFailure(
                    diagnostic.ConnectedSsid,
                    diagnostic.Status);

                await _repository.SaveChangesAsync(
                    cancellationToken);
            }

            return;
        }

        // Solo cerramos el incidente cuando Internet
        // está confirmado como disponible.
        if (diagnostic.IsInternetAvailable == true &&
            incident is not null)
        {
            incident.Resolve();

            await _repository.SaveChangesAsync(
                cancellationToken);
        }
    }

    public Task<IReadOnlyList<WifiIncident>> GetHistoryAsync(
        int take = 50,
        CancellationToken cancellationToken = default)
    {
        return _repository.GetHistoryAsync(
            take, cancellationToken);
    }
}