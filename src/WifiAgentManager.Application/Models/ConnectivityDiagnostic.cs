namespace WifiAgentManager.Application.Models;

public record ConnectivityDiagnostic(
    bool IsWifiConnected,
    string? ConnectedSsid,
    string? GatewayAddress,
    bool? IsGatewayReachable,
    bool? IsDnsWorking,
    bool? IsInternetAvailable,
    string Status,
    DateTime CheckedAtUtc);