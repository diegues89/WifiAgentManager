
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

        // 1. Diagnosticar la conexión actual.
        var initialDiagnostic =
            await _connectivityChecker.DiagnoseAsync(cancellationToken);

        // 2. Si Internet funciona, evaluar failback.
        if (initialDiagnostic.IsInternetAvailable == true)
        {
            return await TryFailbackAsync(
                initialDiagnostic,
                actions,
                cancellationToken);
        }

        // Un diagnóstico no concluyente no debe provocar cambios de red.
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

        // 3. Comprobar cooldown de failover.
        if (!_cooldownService.CanRecover())
        {
            return CreateReport(
                initialDiagnostic,
                null,
                actions,
                false,
                "La recuperación está en cooldown. Se esperará antes de intentar nuevamente.");
        }

        _cooldownService.RegisterRecoveryAttempt();

        // 4. Consultar las redes configuradas y visibles.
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

        // 5. Intentar conectar a las redes alternativas por prioridad.
        foreach (var network in alternatives)
        {
            var verification = await ConnectAndVerifyAsync(
                initialDiagnostic,
                network.Ssid,
                RecoveryActionType.ConnectToNextNetwork,
                actions,
                cancellationToken);

            if (verification.Recovered)
            {
                _cooldownService.Reset();

                return CreateReport(
                    initialDiagnostic,
                    verification.Diagnostic,
                    actions,
                    true,
                    $"Internet se recuperó conectando a {network.Ssid}.");
            }
        }

        // 6. Si ninguna alternativa funcionó, reiniciar el adaptador.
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

        // 7. Esperar a que Windows vuelva a detectar redes.
        IReadOnlyList<WifiNetworkStatus> availableNetworks = [];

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

        // 8. Probar las redes detectadas por prioridad.
        foreach (var network in availableNetworks)
        {
            var action = string.Equals(
                network.Ssid,
                initialDiagnostic.ConnectedSsid,
                StringComparison.OrdinalIgnoreCase)
                    ? RecoveryActionType.ReconnectCurrentNetwork
                    : RecoveryActionType.ConnectToNextNetwork;

            var verification = await ConnectAndVerifyAsync(
                initialDiagnostic,
                network.Ssid,
                action,
                actions,
                cancellationToken);

            if (verification.Recovered)
            {
                _cooldownService.Reset();

                return CreateReport(
                    initialDiagnostic,
                    verification.Diagnostic,
                    actions,
                    true,
                    $"Internet se recuperó conectando a {network.Ssid}.");
            }
        }

        return CreateReport(
            initialDiagnostic,
            null,
            actions,
            false,
            "No se pudo recuperar la conexión a Internet.");
    }

    private async Task<WifiRecoveryReport> TryFailbackAsync(
        ConnectivityDiagnostic initialDiagnostic,
        List<RecoveryActionResult> actions,
        CancellationToken cancellationToken)
    {
        // No se puede evaluar failback si no conocemos la red actual.
        if (string.IsNullOrWhiteSpace(initialDiagnostic.ConnectedSsid))
        {
            return CreateReport(
                initialDiagnostic,
                initialDiagnostic,
                actions,
                true,
                "Internet funciona, pero no se pudo identificar la red actual.");
        }

        var networks = await _networkMonitor.GetStatusAsync(
            cancellationToken);

        var currentNetwork = networks.FirstOrDefault(x =>
            string.Equals(
                x.Ssid,
                initialDiagnostic.ConnectedSsid,
                StringComparison.OrdinalIgnoreCase));

        // Solo se realiza failback desde una red configurada y habilitada.
        if (currentNetwork is null || !currentNetwork.IsEnabled)
        {
            return CreateReport(
                initialDiagnostic,
                initialDiagnostic,
                actions,
                true,
                "Internet funciona correctamente. No se realizará failback porque la red actual no está configurada como red habilitada.");
        }

        // Buscar redes disponibles con prioridad superior.
        var preferredNetworks = networks
            .Where(x =>
                x.IsEnabled &&
                x.IsAvailable &&
                x.Priority < currentNetwork.Priority)
            .OrderBy(x => x.Priority)
            .ToList();

        if (preferredNetworks.Count == 0)
        {
            return CreateReport(
                initialDiagnostic,
                initialDiagnostic,
                actions,
                true,
                "Internet funciona correctamente. No hay redes de mayor prioridad disponibles.");
        }

        //  No repetir intentos de failback continuamente.
        if (!_cooldownService.CanAttemptFailback())
        {
            return CreateReport(
                initialDiagnostic,
                initialDiagnostic,
                actions,
                true,
                "Internet funciona correctamente. El intento de retorno a una red prioritaria está en cooldown.");
        }

        _cooldownService.RegisterFailbackAttempt();

        foreach (var preferredNetwork in preferredNetworks)
        {
            var result = await _recoveryExecutor.ExecuteAsync(
                RecoveryActionType.ConnectToNextNetwork,
                preferredNetwork.Ssid,
                cancellationToken);

            actions.Add(result);

            if (!result.Success)
                continue;

            // Verificar que la red prioritaria realmente tenga Internet.
            await Task.Delay(
                TimeSpan.FromSeconds(8),
                cancellationToken);

            var verification =
                await _connectivityChecker.DiagnoseAsync(cancellationToken);

            if (verification.IsInternetAvailable == true &&
                string.Equals(
                    verification.ConnectedSsid,
                    preferredNetwork.Ssid,
                    StringComparison.OrdinalIgnoreCase))
            {
                _cooldownService.ResetFailback();

                return CreateReport(
                    initialDiagnostic,
                    verification,
                    actions,
                    true,
                    $"Failback exitoso. Se regresó a {preferredNetwork.Ssid}.");
            }

            // La red prioritaria no funcionó.
            // Intentar recuperar la red alternativa original.
            var restoreResult = await _recoveryExecutor.ExecuteAsync(
                RecoveryActionType.ReconnectCurrentNetwork,
                initialDiagnostic.ConnectedSsid,
                cancellationToken);

            actions.Add(restoreResult);

            if (restoreResult.Success)
            {
                await Task.Delay(
                    TimeSpan.FromSeconds(8),
                    cancellationToken);
            }

            var restoredDiagnostic =
                await _connectivityChecker.DiagnoseAsync(cancellationToken);

            if (restoredDiagnostic.IsInternetAvailable == true &&
                string.Equals(
                    restoredDiagnostic.ConnectedSsid,
                    initialDiagnostic.ConnectedSsid,
                    StringComparison.OrdinalIgnoreCase))
            {
                return CreateReport(
                    initialDiagnostic,
                    restoredDiagnostic,
                    actions,
                    true,
                    $"No se pudo regresar a {preferredNetwork.Ssid}. Se conservó la conexión mediante {initialDiagnostic.ConnectedSsid}.");
            }

            // Si no se pudo restaurar la red original, no seguir
            // intentando otros destinos sin una conexión estable.
            return CreateReport(
                initialDiagnostic,
                restoredDiagnostic,
                actions,
                false,
                "Falló el failback y tampoco se pudo restaurar la conexión alternativa original.");
        }

        return CreateReport(
            initialDiagnostic,
            initialDiagnostic,
            actions,
            true,
            "No se pudo conectar a una red de mayor prioridad. Se mantiene la conexión actual.");
    }

    private async Task<(bool Recovered, ConnectivityDiagnostic Diagnostic)>
        ConnectAndVerifyAsync(
            ConnectivityDiagnostic initialDiagnostic,
            string targetSsid,
            RecoveryActionType action,
            List<RecoveryActionResult> actions,
            CancellationToken cancellationToken)
    {
        var result = await _recoveryExecutor.ExecuteAsync(
            action,
            targetSsid,
            cancellationToken);

        actions.Add(result);

        if (!result.Success)
        {
            return (false, initialDiagnostic);
        }

        await Task.Delay(
            TimeSpan.FromSeconds(8),
            cancellationToken);

        var diagnostic =
            await _connectivityChecker.DiagnoseAsync(cancellationToken);

        var connectedToTarget = string.Equals(
            diagnostic.ConnectedSsid,
            targetSsid,
            StringComparison.OrdinalIgnoreCase);

        return (
            diagnostic.IsInternetAvailable == true && connectedToTarget,
            diagnostic);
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
