using WifiAgentManager.Application.Models;

namespace WifiAgentManager.Application.Interfaces;

public interface IWifiScanner
{
    Task<WifiScanResult> ScanAsync(
        CancellationToken cancellationToken = default);
}