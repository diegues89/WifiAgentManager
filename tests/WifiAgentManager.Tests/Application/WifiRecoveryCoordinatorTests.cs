
using Moq;
using WifiAgentManager.Application.Interfaces;
using WifiAgentManager.Application.Models;
using WifiAgentManager.Application.Services;
using WifiAgentManager.Domain.Enums;

namespace WifiAgentManager.Tests.Application;

public class WifiRecoveryCoordinatorTests
{
    private readonly Mock<IConnectivityChecker> _checker = new();
    private readonly Mock<IWifiRecoveryExecutor> _executor = new();
    private readonly Mock<IWifiNetworkRepository> _repository = new();
    private readonly Mock<IWifiScanner> _scanner = new();
    private readonly Mock<IWifiScanParser> _parser = new();

    private readonly Mock<IRecoveryCooldownService> _cooldownService = new();

    public WifiRecoveryCoordinatorTests()
    {
        _cooldownService
            .Setup(x => x.CanRecover())
            .Returns(true);
    }

    private WifiRecoveryCoordinator CreateCoordinator()
    {
        var networkMonitor = new WifiNetworkMonitorService(
        _repository.Object,
        _scanner.Object,
        _parser.Object);

        return new WifiRecoveryCoordinator(
            _checker.Object,
            networkMonitor,
            _executor.Object,
            _cooldownService.Object);
        }

    [Fact]
    public async Task Recover_WhenInternetWorks_ShouldNotExecuteActions()
    {
        var diagnostic = new ConnectivityDiagnostic(
            true, "Wi-Fi SOLA", "192.168.1.1",
            true, true, true, "InternetAvailable",
            DateTime.UtcNow);

        _checker.Setup(x => x.DiagnoseAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(diagnostic);

        var result = await CreateCoordinator().RecoverAsync();

        Assert.True(result.Recovered);
        Assert.Empty(result.Actions);

        _executor.Verify(
            x => x.ExecuteAsync(
                It.IsAny<RecoveryActionType>(),
                It.IsAny<string?>(),
                It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task Recover_WhenAlternativeNetworkIsAvailable_ShouldTryIt()
    {
        var initial = new ConnectivityDiagnostic(
            true, "Wi-Fi SOLA", "192.168.1.1",
            true, true, false, "InternetUnavailable",
            DateTime.UtcNow);

        var final = new ConnectivityDiagnostic(
            true, "Wi-Fi SOLA_5G", "192.168.1.1",
            true, true, true, "InternetAvailable",
            DateTime.UtcNow);

        _checker.SetupSequence(x => x.DiagnoseAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(initial)
            .ReturnsAsync(final);

        ConfigureNetworks(
            new WifiNetworkStatus(
                "Wi-Fi SOLA_5G", "Router 1", "Proveedor 1",
                2, true, true, 80, "5 GHz", 36, "AA:BB:CC:DD:EE:FF"));

        _executor.Setup(x => x.ExecuteAsync(
                RecoveryActionType.ConnectToNextNetwork,
                "Wi-Fi SOLA_5G",
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new RecoveryActionResult(
                RecoveryActionType.ConnectToNextNetwork,
                true,
                "Conexión aceptada",
                DateTime.UtcNow));

        var result = await CreateCoordinator().RecoverAsync();

        Assert.True(result.Recovered);
        Assert.Single(result.Actions);

        _executor.Verify(
            x => x.ExecuteAsync(
                RecoveryActionType.ConnectToNextNetwork,
                "Wi-Fi SOLA_5G",
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task Recover_WhenNoNetworksAreVisible_ShouldRestartAdapter()
    {
        var initial = new ConnectivityDiagnostic(
            true, "Wi-Fi SOLA", "192.168.1.1",
            false, false, false, "InternetUnavailable",
            DateTime.UtcNow);

        _checker.Setup(x => x.DiagnoseAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(initial);

        ConfigureNetworks();

        _executor.Setup(x => x.ExecuteAsync(
                RecoveryActionType.RestartWifiAdapter,
                null,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new RecoveryActionResult(
                RecoveryActionType.RestartWifiAdapter,
                true,
                "Adaptador reiniciado",
                DateTime.UtcNow));

        var result = await CreateCoordinator().RecoverAsync();

        Assert.False(result.Recovered);

        _executor.Verify(
            x => x.ExecuteAsync(
                RecoveryActionType.RestartWifiAdapter,
                null,
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    private void ConfigureNetworks(params WifiNetworkStatus[] networks)
    {
        _repository.Setup(x => x.GetAllAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(networks
                .Select(x => new WifiAgentManager.Domain.Entities.WifiNetwork(
                    x.Ssid,
                    x.RouterName,
                    x.ProviderName,
                    WifiBand.Unknown,
                    x.Priority))
                .ToList());

        _scanner.Setup(x => x.ScanAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new WifiScanResult(
                "simulated scan",
                "",
                0,
                DateTime.UtcNow));

        _parser.Setup(x => x.Parse(It.IsAny<string>()))
        .Returns(networks.Select(x => new WifiAvailableNetwork(
            x.Ssid,
            x.Bssid ?? "",
            x.Signal ?? 0,
            "Infrastructure",
            "802.11ac",
            x.Band ?? "",
            x.Channel ?? 0,
            "WPA2-Personal",
            "CCMP")).ToList());
    }
    [Fact]
    public async Task Recover_WhenCooldownIsActive_ShouldNotExecuteActions()
    {
        var diagnostic = new ConnectivityDiagnostic(
            true, "Wi-Fi SOLA", "192.168.1.1",
            false, false, false, "InternetUnavailable",
            DateTime.UtcNow);

        _checker.Setup(x => x.DiagnoseAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(diagnostic);

        _cooldownService
            .Setup(x => x.CanRecover())
            .Returns(false);

        var result = await CreateCoordinator().RecoverAsync();

        Assert.False(result.Recovered);
        Assert.Empty(result.Actions);

        _executor.Verify(
            x => x.ExecuteAsync(
                It.IsAny<RecoveryActionType>(),
                It.IsAny<string?>(),
                It.IsAny<CancellationToken>()),
            Times.Never);
    }
}
