using WifiAgentManager.Application.Models;
using WifiAgentManager.Application.Services;
using WifiAgentManager.Domain.Enums;

namespace WifiAgentManager.Tests.Application;

public class RecoveryDecisionServiceTests
{
    private readonly RecoveryDecisionService _service = new();

    [Fact]
    public void Decide_WhenWifiDisconnected_ShouldRestartAdapter()
    {
        var diagnostic = new ConnectivityDiagnostic(
            false,
            null,
            null,
            null,
            null,
            null,
            "WifiDisconnected",
            DateTime.UtcNow);

        var result = _service.Decide(diagnostic);

        Assert.Equal(
            RecoveryActionType.RestartWifiAdapter,
            result.Action);

        Assert.False(result.Success);
    }

    [Fact]
    public void Decide_WhenDnsFails_ShouldNotChangeNetwork()
    {
        var diagnostic = new ConnectivityDiagnostic(
            true,
            "Wi-Fi SOLA",
            "192.168.1.1",
            true,
            false,
            false,
            "DnsFailure",
            DateTime.UtcNow);

        var result = _service.Decide(diagnostic);

        Assert.Equal(RecoveryActionType.None, result.Action);
    }

    [Fact]
    public void Decide_WhenGatewayIsUnavailable_ShouldTryNextNetwork()
    {
        var diagnostic = new ConnectivityDiagnostic(
            true,
            "Wi-Fi SOLA",
            "192.168.1.1",
            false,
            true,
            false,
            "InternetUnavailable",
            DateTime.UtcNow);

        var result = _service.Decide(diagnostic);

        Assert.Equal(
            RecoveryActionType.ConnectToNextNetwork,
            result.Action);
    }

    [Fact]
    public void Decide_WhenInternetIsAvailable_ShouldDoNothing()
    {
        var diagnostic = new ConnectivityDiagnostic(
            true,
            "Wi-Fi SOLA",
            "192.168.1.1",
            true,
            true,
            true,
            "InternetAvailable",
            DateTime.UtcNow);

        var result = _service.Decide(diagnostic);

        Assert.Equal(RecoveryActionType.None, result.Action);
    }

    [Fact]
    public void Decide_WhenDiagnosticIsInconclusive_ShouldDoNothing()
    {
        var diagnostic = new ConnectivityDiagnostic(
            true,
            "Wi-Fi SOLA",
            "192.168.1.1",
            null,
            null,
            null,
            "Unknown",
            DateTime.UtcNow);

        var result = _service.Decide(diagnostic);

        Assert.Equal(RecoveryActionType.None, result.Action);
    }
}