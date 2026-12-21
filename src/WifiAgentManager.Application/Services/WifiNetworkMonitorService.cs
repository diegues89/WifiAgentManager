using WifiAgentManager.Application.Interfaces;
using WifiAgentManager.Application.Models;

namespace WifiAgentManager.Application.Services;

public class WifiNetworkMonitorService
{
    private readonly IWifiNetworkRepository _repository;
    private readonly IWifiScanner _scanner;
    private readonly IWifiScanParser _parser;

    public WifiNetworkMonitorService(
        IWifiNetworkRepository repository,
        IWifiScanner scanner,
        IWifiScanParser parser)
    {
        _repository = repository;
        _scanner = scanner;
        _parser = parser;
    }

    public async Task<IReadOnlyList<WifiNetworkStatus>> GetStatusAsync(
        CancellationToken cancellationToken = default)
    {
        // 1. Obtener las redes configuradas.
        var configuredNetworks = await _repository.GetAllAsync(
            cancellationToken);

        // 2. Consultar Windows.
        var scan = await _scanner.ScanAsync(cancellationToken);

        if (scan.ExitCode != 0)
        {
            throw new InvalidOperationException(
                $"Error al consultar las redes WiFi: {scan.Error}");
        }

        // 3. Interpretar la respuesta.
        var availableNetworks = _parser.Parse(scan.Output);

        // 4. Comparar ambas colecciones.
        return configuredNetworks
            .OrderBy(x => x.Priority)
            .Select(configured =>
            {
                var detected = availableNetworks
                    .Where(x =>
                        string.Equals(
                            x.Ssid,
                            configured.Ssid,
                            StringComparison.OrdinalIgnoreCase))
                    .OrderByDescending(x => x.Signal)
                    .FirstOrDefault();

                return new WifiNetworkStatus(
                    configured.Ssid,
                    configured.RouterName,
                    configured.ProviderName,
                    configured.Priority,
                    configured.IsEnabled,
                    detected is not null,
                    detected?.Signal,
                    detected?.Band,
                    detected?.Channel,
                    detected?.Bssid);
            })
            .ToList();
    }
}