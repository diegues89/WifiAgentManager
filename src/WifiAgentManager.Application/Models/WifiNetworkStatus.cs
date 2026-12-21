namespace WifiAgentManager.Application.Models;

public record WifiNetworkStatus(
    string Ssid,
    string RouterName,
    string ProviderName,
    int Priority,
    bool IsEnabled,
    bool IsAvailable,
    int? Signal,
    string? Band,
    int? Channel,
    string? Bssid);