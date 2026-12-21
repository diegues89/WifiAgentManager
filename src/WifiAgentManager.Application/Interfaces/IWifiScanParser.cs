using WifiAgentManager.Application.Models;

namespace WifiAgentManager.Application.Interfaces;

public interface IWifiScanParser
{
    IReadOnlyList<WifiAvailableNetwork> Parse(string output);
}