
using System.Diagnostics;
using System.Text;
using WifiAgentManager.Application.Interfaces;
using WifiAgentManager.Application.Models;
using WifiAgentManager.Domain.Enums;

namespace WifiAgentManager.Infrastructure.Services;

public class WindowsWifiRecoveryExecutor : IWifiRecoveryExecutor
{
    private readonly IWifiNetworkRepository _networkRepository;

    public WindowsWifiRecoveryExecutor(
        IWifiNetworkRepository networkRepository)
    {
        _networkRepository = networkRepository;
    }

    public async Task<RecoveryActionResult> ExecuteAsync(
        RecoveryActionType action,
        string? targetSsid = null,
        CancellationToken cancellationToken = default)
    {
        if (action == RecoveryActionType.RestartWifiAdapter)
        {
            return await RestartWifiAdapterAsync(cancellationToken);
        }
        if (action != RecoveryActionType.ReconnectCurrentNetwork &&
            action != RecoveryActionType.ConnectToNextNetwork)
        {
            return CreateResult(
                action,
                false,
                "Acción todavía no implementada.");
        }
        
        if (string.IsNullOrWhiteSpace(targetSsid))
        {
            return CreateResult(
                action,
                false,
                "No se especificó una red WiFi de destino.");
        }

        var networks = await _networkRepository.GetAllAsync(
            cancellationToken);

        var authorizedNetwork = networks.FirstOrDefault(network =>
            network.IsEnabled &&
            string.Equals(
                network.Ssid,
                targetSsid,
                StringComparison.Ordinal));

        if (authorizedNetwork is null)
        {
            return CreateResult(
                action,
                false,
                $"La red '{targetSsid}' no está configurada o está deshabilitada.");
        }

        return await ConnectAsync(
            action,
            authorizedNetwork.Ssid,
            cancellationToken);
    }

    private static async Task<RecoveryActionResult> ConnectAsync(
        RecoveryActionType action,
        string targetSsid,
        CancellationToken cancellationToken)
    {
        var startInfo = new ProcessStartInfo
        {
            FileName = "netsh.exe",
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true,
            StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding = Encoding.UTF8
        };

        startInfo.ArgumentList.Add("wlan");
        startInfo.ArgumentList.Add("connect");
        startInfo.ArgumentList.Add($"name={targetSsid}");
        startInfo.ArgumentList.Add($"ssid={targetSsid}");

        try
        {
            using var process = new Process
            {
                StartInfo = startInfo
            };

            process.Start();

            var outputTask = process.StandardOutput.ReadToEndAsync();
            var errorTask = process.StandardError.ReadToEndAsync();

            await process.WaitForExitAsync(cancellationToken);

            var output = await outputTask;
            var error = await errorTask;

            if (process.ExitCode != 0)
            {
                return CreateResult(
                    action,
                    false,
                    $"Windows no pudo iniciar la conexión. {error} {output}");
            }

            return CreateResult(
                action,
                true,
                $"Windows aceptó la solicitud de conexión a {targetSsid}. " +
                "Falta verificar la conectividad.");
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            return CreateResult(
                action,
                false,
                $"Error ejecutando la reconexión: {ex.Message}");
        }
    }

    private static RecoveryActionResult CreateResult(
        RecoveryActionType action,
        bool success,
        string message)
    {
        return new RecoveryActionResult(
            action,
            success,
            message,
            DateTime.UtcNow);
    }
    private static async Task<RecoveryActionResult> RestartWifiAdapterAsync(
    CancellationToken cancellationToken)
    {
        const string interfaceName = "Wi-Fi";

        try
        {
            var disableResult = await ExecuteNetshAsync(
                "interface", "set", "interface",
                $"name={interfaceName}", "admin=disabled",
                cancellationToken);

            if (disableResult.ExitCode != 0)
            {
                return CreateResult(
                    RecoveryActionType.RestartWifiAdapter,
                    false,
                    $"No se pudo deshabilitar el adaptador: {disableResult.Error}");
            }

            try
            {
                await Task.Delay(
                    TimeSpan.FromSeconds(3),
                    cancellationToken);
            }
            finally
            {
                // Intentamos volver a habilitarlo incluso si se cancela la espera.
                var enableResult = await ExecuteNetshAsync(
                    "interface", "set", "interface",
                    $"name={interfaceName}", "admin=enabled",
                    CancellationToken.None);

                if (enableResult.ExitCode != 0)
                {
                    throw new InvalidOperationException(
                        $"No se pudo volver a habilitar el adaptador: {enableResult.Error}");
                }
            }

            return CreateResult(
                RecoveryActionType.RestartWifiAdapter,
                true,
                "Se reinició el adaptador WiFi. Falta verificar que vuelva a detectar redes.");
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            return CreateResult(
                RecoveryActionType.RestartWifiAdapter,
                false,
                $"Error al reiniciar el adaptador WiFi: {ex.Message}");
        }
    }
    private static async Task<(int ExitCode, string Output, string Error)>
    ExecuteNetshAsync(
        string arg1,
        string arg2,
        string arg3,
        string arg4,
        string arg5,
        CancellationToken cancellationToken)
    {
        var startInfo = new ProcessStartInfo
        {
            FileName = "netsh.exe",
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true
        };

        startInfo.ArgumentList.Add(arg1);
        startInfo.ArgumentList.Add(arg2);
        startInfo.ArgumentList.Add(arg3);
        startInfo.ArgumentList.Add(arg4);
        startInfo.ArgumentList.Add(arg5);

        using var process = new Process { StartInfo = startInfo };

        process.Start();

        var outputTask = process.StandardOutput.ReadToEndAsync();
        var errorTask = process.StandardError.ReadToEndAsync();

        await process.WaitForExitAsync(cancellationToken);

        return (
            process.ExitCode,
            await outputTask,
            await errorTask);
    }
}
