
using WifiAgentManager.Application.Interfaces;
using WifiAgentManager.Application.Models;
using WifiAgentManager.Domain.Enums;

namespace WifiAgentManager.Application.Services;

public class WifiRecoveryCoordinator : IWifiRecoveryCoordinator
{
    private readonly IConnectivityChecker _connectivityChecker;
    private readonly WifiNetworkMonitorService _networkMonitor;
    private readonly IWifiRecoveryExecutor _recoveryExecutor;

    private readonly IRecoveryCooldownService _cooldownService;

    public WifiRecoveryCoordinator(
        IConnectivityChecker connectivityChecker,
        WifiNetworkMonitorService networkMonitor,
        IWifiRecoveryExecutor recoveryExecutor,
        IRecoveryCooldownService cooldownService)
    {
        _connectivityChecker = connectivityChecker;
        _networkMonitor = networkMonitor;
        _recoveryExecutor = recoveryExecutor;
        _cooldownService = cooldownService;
    }

    public async Task<WifiRecoveryReport> RecoverAsync(
        CancellationToken cancellationToken = default)
    {
        var actions = new List<RecoveryActionResult>();

        if (!_cooldownService.CanRecover())
        {
            return CreateReport(
                initialDiagnostic: await _connectivityChecker.DiagnoseAsync(cancellationToken),
                finalDiagnostic: null,
                actions: actions,
                recovered: false,
                message: "La recuperación está en cooldown. Se esperará antes de intentar nuevamente.");
        }

        // 1. Diagnosticar la conexión.
        var initialDiagnostic =
            await _connectivityChecker.DiagnoseAsync(cancellationToken);

        _cooldownService.RegisterRecoveryAttempt();

        if (initialDiagnostic.IsInternetAvailable == true)
        {
            return CreateReport(
                initialDiagnostic,
                initialDiagnostic,
                actions,
                true,
                "Internet funciona correctamente. No se necesita recuperación.");
        }
        if (initialDiagnostic.IsWifiConnected &&
            initialDiagnostic.IsInternetAvailable is null)
        {
            return CreateReport(
                initialDiagnostic,
                null,
                actions,
                false,
                "El diagnóstico no es concluyente. No se ejecutará ninguna acción.");
        }

        if (initialDiagnostic.IsInternetAvailable is null)
        {
            return CreateReport(
                initialDiagnostic,
                null,
                actions,
                false,
                "El diagnóstico no es concluyente. No se ejecutará ninguna acción.");
        }

        // 2. Consultar las redes configuradas y visibles.
        var networks = await _networkMonitor.GetStatusAsync(
            cancellationToken);

        var alternatives = networks
            .Where(x =>
                x.IsEnabled &&
                x.IsAvailable &&
                !string.Equals(
                    x.Ssid,
                    initialDiagnostic.ConnectedSsid,
                    StringComparison.OrdinalIgnoreCase))
            .OrderBy(x => x.Priority)
            .ToList();

        // 3. Si existe otra red, probar las alternativas por orden de prioridad.
        if (alternatives.Count > 0)
        {
            foreach (var network in alternatives)
            {
                // Intentar conectar a la red alternativa.
                var result = await _recoveryExecutor.ExecuteAsync(
                    RecoveryActionType.ConnectToNextNetwork,
                    network.Ssid,
                    cancellationToken);

                actions.Add(result);

                // Si Windows no pudo iniciar la conexión, probar la siguiente.
                if (!result.Success)
                    continue;

                // Verificar si recuperamos Internet.
                var verification = await VerifyRecoveryAsync(
                    initialDiagnostic,
                    actions,
                    cancellationToken);

                if (verification.Recovered)
                    return verification;
            }
        }

        // 4. No hay una alternativa visible.
        // Reiniciar el adaptador WiFi.
        var restartResult = await _recoveryExecutor.ExecuteAsync(
            RecoveryActionType.RestartWifiAdapter,
            cancellationToken: cancellationToken);

        actions.Add(restartResult);

        if (!restartResult.Success)
        {
            return CreateReport(
                initialDiagnostic,
                null,
                actions,
                false,
                "No se pudo reiniciar el adaptador WiFi.");
        }

        // 5. Esperar a que Windows recupere el adaptador.
        IReadOnlyList<WifiNetworkStatus>? availableNetworks = null;

        for (var attempt = 1; attempt <= 5; attempt++)
        {
            await Task.Delay(
                TimeSpan.FromSeconds(3),
                cancellationToken);

            try
            {
                var currentNetworks =
                    await _networkMonitor.GetStatusAsync(cancellationToken);

                availableNetworks = currentNetworks
                    .Where(x => x.IsEnabled && x.IsAvailable)
                    .OrderBy(x => x.Priority)
                    .ToList();

                if (availableNetworks.Count > 0)
                    break;
            }
            catch (InvalidOperationException)
            {
                // El adaptador todavía puede estar inicializándose.
            }
        }

        // 6. Si volvieron a aparecer redes, conectar a la prioritaria.
        if (availableNetworks is { Count: > 0 })
        {
            var selectedNetwork = availableNetworks[0];

            var action = string.Equals(
                selectedNetwork.Ssid,
                initialDiagnostic.ConnectedSsid,
                StringComparison.OrdinalIgnoreCase)
                    ? RecoveryActionType.ReconnectCurrentNetwork
                    : RecoveryActionType.ConnectToNextNetwork;

            var connectionResult = await _recoveryExecutor.ExecuteAsync(
                action,
                selectedNetwork.Ssid,
                cancellationToken);

            actions.Add(connectionResult);

            if (!connectionResult.Success)
            {
                return CreateReport(
                    initialDiagnostic,
                    null,
                    actions,
                    false,
                    "Las redes volvieron a aparecer, pero no se pudo iniciar la conexión.");
            }

            return await VerifyRecoveryAsync(
                initialDiagnostic,
                actions,
                cancellationToken);
        }

        return CreateReport(
            initialDiagnostic,
            null,
            actions,
            false,
            "Después de reiniciar el adaptador no se detectaron redes configuradas.");
    }

    private async Task<WifiRecoveryReport> VerifyRecoveryAsync(
        ConnectivityDiagnostic initialDiagnostic,
        List<RecoveryActionResult> actions,
        CancellationToken cancellationToken)
    {
        // Dar tiempo a Windows para establecer la conexión.
        await Task.Delay(
            TimeSpan.FromSeconds(8),
            cancellationToken);

        var finalDiagnostic =
            await _connectivityChecker.DiagnoseAsync(cancellationToken);

        var recovered = finalDiagnostic.IsInternetAvailable == true;

        return CreateReport(
            initialDiagnostic,
            finalDiagnostic,
            actions,
            recovered,
            recovered
                ? "La conexión a Internet se recuperó correctamente."
                : "Se intentó recuperar la conexión, pero Internet todavía no está disponible.");
    }

    private static WifiRecoveryReport CreateReport(
        ConnectivityDiagnostic initialDiagnostic,
        ConnectivityDiagnostic? finalDiagnostic,
        IReadOnlyList<RecoveryActionResult> actions,
        bool recovered,
        string message)
    {
        return new WifiRecoveryReport(
            initialDiagnostic,
            finalDiagnostic,
            actions,
            recovered,
            message,
            DateTime.UtcNow);
    }
}
