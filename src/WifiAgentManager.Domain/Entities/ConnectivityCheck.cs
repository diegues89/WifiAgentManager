namespace WifiAgentManager.Domain.Entities;

public class ConnectivityCheck
{
    private ConnectivityCheck() { }

    public ConnectivityCheck(
        string? connectedSsid,
        string? gatewayAddress,
        bool? isGatewayReachable,
        bool? isDnsWorking,
        bool? isInternetAvailable,
        string status)
    {
        Id = Guid.NewGuid();
        ConnectedSsid = connectedSsid;
        GatewayAddress = gatewayAddress;
        IsGatewayReachable = isGatewayReachable;
        IsDnsWorking = isDnsWorking;
        IsInternetAvailable = isInternetAvailable;
        Status = status;
        CheckedAtUtc = DateTime.UtcNow;
    }

    public Guid Id { get; private set; }
    public string? ConnectedSsid { get; private set; }
    public string? GatewayAddress { get; private set; }
    public bool? IsGatewayReachable { get; private set; }
    public bool? IsDnsWorking { get; private set; }
    public bool? IsInternetAvailable { get; private set; }
    public string Status { get; private set; } = string.Empty;
    public DateTime CheckedAtUtc { get; private set; }
}