
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using WifiAgentManager.Application.Interfaces;
using WifiAgentManager.Application.Options;
using WifiAgentManager.Application.Services;

namespace WifiAgentManager.Infrastructure.Services.Background;

public class WifiMonitoringWorker : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<WifiMonitoringWorker> _logger;
    private readonly WifiHomeOptions _homeOptions;

    private static readonly TimeSpan Interval =
        TimeSpan.FromSeconds(10);

    private bool _homeModeActive;
    private DateTime? _disconnectedSinceUtc;

    public WifiMonitoringWorker(
        IServiceScopeFactory scopeFactory,
        ILogger<WifiMonitoringWorker> logger,
        IOptions<WifiHomeOptions> homeOptions)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
        _homeOptions = homeOptions.Value;
    }

    protected override async Task ExecuteAsync(
        CancellationToken stoppingToken)
    {
        _logger.LogInformation(
            "WiFi Monitoring Worker iniciado.");

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var scope = _scopeFactory.CreateScope();

                // 1. Obtener las redes configuradas desde SQL Server.
                var networkRepository = scope.ServiceProvider
                    .GetRequiredService<IWifiNetworkRepository>();

                var configuredNetworks = await networkRepository.GetAllAsync(
                    stoppingToken);

                // Solamente las redes habilitadas se consideran redes de casa.
                var homeNetworks = configuredNetworks
                    .Where(x => x.IsEnabled)
                    .Select(x => x.Ssid)
                    .ToHashSet(StringComparer.OrdinalIgnoreCase);

                // 2. Consultar la conexión WiFi actual.
                var connectionProvider = scope.ServiceProvider
                    .GetRequiredService<IWifiConnectionProvider>();

                var connection = await connectionProvider.GetConnectionAsync(
                    stoppingToken);

                if (connection.IsConnected &&
                    !string.IsNullOrWhiteSpace(connection.Ssid))
                {
                    if (homeNetworks.Contains(connection.Ssid))
                    {
                        _homeModeActive = true;
                        _disconnectedSinceUtc = null;

                        _logger.LogInformation(
                            "Modo casa activo. Red conectada: {Ssid}",
                            connection.Ssid);
                    }
                    else
                    {
                        _homeModeActive = false;
                        _disconnectedSinceUtc = null;

                        _logger.LogInformation(
                            "Red externa detectada: {Ssid}. " +
                            "Monitoreo suspendido.",
                            connection.Ssid);
                    }
                }
                else if (_homeModeActive)
                {
                    // 3. Mantener el modo casa durante el período de gracia.
                    _disconnectedSinceUtc ??= DateTime.UtcNow;

                    var disconnectedTime =
                        DateTime.UtcNow - _disconnectedSinceUtc.Value;

                    if (disconnectedTime <= _homeOptions.GracePeriod)
                    {
                        _logger.LogWarning(
                            "WiFi desconectado. Modo casa activo. " +
                            "Tiempo restante: {Remaining}",
                            _homeOptions.GracePeriod - disconnectedTime);
                    }
                    else
                    {
                        _homeModeActive = false;
                        _disconnectedSinceUtc = null;

                        _logger.LogWarning(
                            "Finalizó el período de gracia. " +
                            "Modo casa desactivado.");
                    }
                }

                // 4. Si estamos en modo casa, diagnosticar y evaluar recuperación.
                if (_homeModeActive)
                {
                    var diagnosticService = scope.ServiceProvider
                        .GetRequiredService<ConnectivityDiagnosticService>();

                    var diagnostic = await diagnosticService.DiagnoseAndSaveAsync(
                        stoppingToken);

                    var incidentService = scope.ServiceProvider
                        .GetRequiredService<WifiIncidentService>();

                    await incidentService.ProcessDiagnosticAsync(
                        diagnostic,
                        stoppingToken);

                    _logger.LogInformation(
                        "Diagnóstico WiFi: SSID={Ssid}, Estado={Status}, " +
                        "Internet={Internet}",
                        diagnostic.ConnectedSsid,
                        diagnostic.Status,
                        diagnostic.IsInternetAvailable);

                    // 5. Evaluar failover o failback en cada ciclo.
                    var recoveryCoordinator = scope.ServiceProvider
                        .GetRequiredService<IWifiRecoveryCoordinator>();

                    var recoveryReport = await recoveryCoordinator.RecoverAsync(
                        stoppingToken);

                    _logger.LogInformation(
                        "Evaluación WiFi: Recuperado={Recovered}, " +
                        "Acciones={ActionCount}, Mensaje={Message}",
                        recoveryReport.Recovered,
                        recoveryReport.Actions.Count,
                        recoveryReport.Message);
                }
            }
            catch (OperationCanceledException)
                when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Error ejecutando el monitoreo WiFi.");
            }

            try
            {
                await Task.Delay(Interval, stoppingToken);
            }
            catch (OperationCanceledException)
                when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
        }

        _logger.LogInformation(
            "WiFi Monitoring Worker detenido.");
    }
}
