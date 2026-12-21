using System.Net;
using System.Net.Http;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using WifiAgentManager.Application.Interfaces;
using WifiAgentManager.Application.Models;

namespace WifiAgentManager.Infrastructure.Services;

public class WindowsConnectivityChecker : IConnectivityChecker
{
    private readonly IWifiConnectionProvider _connectionProvider;
    private readonly IHttpClientFactory _httpClientFactory;

    public WindowsConnectivityChecker(
        IWifiConnectionProvider connectionProvider,
        IHttpClientFactory httpClientFactory)
    {
        _connectionProvider = connectionProvider;
        _httpClientFactory = httpClientFactory;
    }

    public async Task<ConnectivityDiagnostic> DiagnoseAsync(
        CancellationToken cancellationToken = default)
    {
        var connection = await _connectionProvider.GetConnectionAsync(
            cancellationToken);

        if (!connection.IsConnected)
        {
            return new ConnectivityDiagnostic(
                false, null, null, null, null, null,
                "WifiDisconnected", DateTime.UtcNow);
        }

        string? gatewayAddress = null;
        bool? gatewayReachable = null;

        var wifiInterface = NetworkInterface.GetAllNetworkInterfaces()
            .FirstOrDefault(x =>
                x.Name.Equals(
                    connection.InterfaceName,
                    StringComparison.OrdinalIgnoreCase));

        var gateway = wifiInterface?.GetIPProperties()
            .GatewayAddresses
            .FirstOrDefault(x =>
                x.Address.AddressFamily == AddressFamily.InterNetwork &&
                !x.Address.Equals(IPAddress.Any));

        if (gateway is not null)
        {
            gatewayAddress = gateway.Address.ToString();

            try
            {
                using var ping = new Ping();
                var reply = await ping.SendPingAsync(
                    gateway.Address, 1500);

                gatewayReachable = reply.Status == IPStatus.Success;
            }
            catch (PingException)
            {
                gatewayReachable = false;
            }
        }

        bool dnsWorking;

        try
        {
            var addresses = await Dns.GetHostAddressesAsync(
                "www.microsoft.com", cancellationToken);

            dnsWorking = addresses.Length > 0;
        }
        catch (SocketException)
        {
            dnsWorking = false;
        }

        bool internetAvailable;

        try
        {
            var client = _httpClientFactory.CreateClient("ConnectivityCheck");

            using var response = await client.GetAsync(
                "https://www.microsoft.com",
                HttpCompletionOption.ResponseHeadersRead,
                cancellationToken);

            internetAvailable = response.IsSuccessStatusCode;
        }
        catch (HttpRequestException)
        {
            internetAvailable = false;
        }
        catch (TaskCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            internetAvailable = false;
        }

        var status = internetAvailable
            ? "InternetAvailable"
            : !dnsWorking
                ? "DnsFailure"
                : "InternetUnavailable";

        return new ConnectivityDiagnostic(
            true,
            connection.Ssid,
            gatewayAddress,
            gatewayReachable,
            dnsWorking,
            internetAvailable,
            status,
            DateTime.UtcNow);
    }
}