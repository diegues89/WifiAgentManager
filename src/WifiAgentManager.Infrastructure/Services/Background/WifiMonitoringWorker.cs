
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using WifiAgentManager.Application.Interfaces;
using WifiAgentManager.Application.Services;

namespace WifiAgentManager.Infrastructure.Services.Background;

public class WifiMonitoringWorker : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<WifiMonitoringWorker> _logger;

    private static readonly TimeSpan Interval =
        TimeSpan.FromSeconds(30);

    public WifiMonitoringWorker(
        IServiceScopeFactory scopeFactory,
        ILogger<WifiMonitoringWorker> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(
        CancellationToken stoppingToken)
    {
        _logger.LogInformation("WiFi Monitoring Worker iniciado.");

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var scope = _scopeFactory.CreateScope();

                var diagnosticService = scope.ServiceProvider
                    .GetRequiredService<ConnectivityDiagnosticService>();

                var result = await diagnosticService.DiagnoseAndSaveAsync(
                    stoppingToken);

                var incidentService = scope.ServiceProvider
                    .GetRequiredService<WifiIncidentService>();

                await incidentService.ProcessDiagnosticAsync(
                    result,
                    stoppingToken);

                _logger.LogInformation(
                    "Diagnóstico WiFi: SSID={Ssid}, Estado={Status}, Internet={Internet}",
                    result.ConnectedSsid,
                    result.Status,
                    result.IsInternetAvailable);

                // Recuperar solamente cuando el diagnóstico
                // confirma que Internet no está disponible.
                if (result.IsInternetAvailable == false)
                {
                    var recoveryCoordinator = scope.ServiceProvider
                        .GetRequiredService<IWifiRecoveryCoordinator>();

                    var recoveryReport = await recoveryCoordinator.RecoverAsync(
                        stoppingToken);

                    _logger.LogInformation(
                        "Recuperación WiFi: Recuperado={Recovered}, " +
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

        _logger.LogInformation("WiFi Monitoring Worker detenido.");
    }
}
