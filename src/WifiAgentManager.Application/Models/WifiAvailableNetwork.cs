namespace WifiAgentManager.Application.Models;

public record WifiAvailableNetwork(
    string Ssid,
    string Bssid,
    int Signal,
    string NetworkType,
    string RadioType,
    string Band,
    int Channel,
    string Authentication,
    string Encryption);