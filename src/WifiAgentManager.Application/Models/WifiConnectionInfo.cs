namespace WifiAgentManager.Application.Models;

public record WifiConnectionInfo(
    bool IsConnected,
    string InterfaceName,
    string? Ssid,
    string? Bssid,
    int? Signal,
    string? RadioType,
    string? Band,
    int? Channel,
    double? ReceiveRate,
    double? TransmitRate);