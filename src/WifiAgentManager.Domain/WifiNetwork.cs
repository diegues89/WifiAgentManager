using WifiAgentManager.Domain.Enums;

namespace WifiAgentManager.Domain.Entities;

public class WifiNetwork
{
    private WifiNetwork()
    {
    }

    public WifiNetwork(
        string ssid,
        string routerName,
        string providerName,
        WifiBand band,
        int priority)
    {
        if (string.IsNullOrWhiteSpace(ssid))
            throw new ArgumentException("SSID is required.");

        if (priority < 1)
            throw new ArgumentException("Priority must be greater than zero.");

        Id = Guid.NewGuid();
        Ssid = ssid;
        RouterName = routerName;
        ProviderName = providerName;
        Band = band;
        Priority = priority;
        IsEnabled = true;
        CreatedAtUtc = DateTime.UtcNow;
    }

    public Guid Id { get; private set; }

    public string Ssid { get; private set; } = string.Empty;

    public string RouterName { get; private set; } = string.Empty;

    public string ProviderName { get; private set; } = string.Empty;

    public WifiBand Band { get; private set; }

    public int Priority { get; private set; }

    public bool IsEnabled { get; private set; }

    public DateTime CreatedAtUtc { get; private set; }
}