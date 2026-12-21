using System.Text.RegularExpressions;
using WifiAgentManager.Application.Interfaces;
using WifiAgentManager.Application.Models;

namespace WifiAgentManager.Infrastructure.Services;

public class WindowsWifiScanParser : IWifiScanParser
{
    public IReadOnlyList<WifiAvailableNetwork> Parse(string output)
    {
        var networks = new List<WifiAvailableNetwork>();

        string ssid = string.Empty;
        string networkType = string.Empty;
        string authentication = string.Empty;
        string encryption = string.Empty;

        NetworkBuilder? current = null;

        foreach (var line in output.Split(
                     new[] { "\r\n", "\n" },
                     StringSplitOptions.None))
        {
            if (TryGetValue(line, @"SSID\s+\d+", out var value))
            {
                ssid = value;
                networkType = string.Empty;
                authentication = string.Empty;
                encryption = string.Empty;
                current = null;
                continue;
            }

            if (TryGetValue(line, @"Tipo de red", out value))
            {
                networkType = value;
                continue;
            }

            if (TryGetValue(line, @"Autenticación", out value))
            {
                authentication = value;
                continue;
            }

            if (TryGetValue(line, @"Cifrado", out value))
            {
                encryption = value;
                continue;
            }

            if (TryGetValue(line, @"BSSID\s+\d+", out value))
            {
                current = new NetworkBuilder
                {
                    Ssid = ssid,
                    Bssid = value,
                    NetworkType = networkType,
                    Authentication = authentication,
                    Encryption = encryption
                };

                networks.Add(current.ToModel());
                continue;
            }

            if (current is null)
                continue;

            if (TryGetValue(line, @"Señal", out value))
            {
                current.Signal = ParseNumber(value);
            }
            else if (TryGetValue(line, @"Tipo de radio", out value))
            {
                current.RadioType = value;
            }
            else if (TryGetValue(line, @"Banda", out value))
            {
                current.Band = value;
            }
            else if (TryGetValue(line, @"Canal", out value))
            {
                current.Channel = ParseNumber(value);
            }

            // Actualizamos el registro después de completar sus datos.
            var index = networks.Count - 1;
            networks[index] = current.ToModel();
        }

        return networks;
    }

    private static bool TryGetValue(
        string line,
        string label,
        out string value)
    {
        var match = Regex.Match(
            line,
            @"^\s*" + label + @"\s*:\s*(.*?)\s*$",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

        value = match.Success ? match.Groups[1].Value.Trim() : string.Empty;

        return match.Success;
    }

    private static int ParseNumber(string value)
    {
        var match = Regex.Match(value, @"\d+");

        return match.Success
            ? int.Parse(match.Value)
            : 0;
    }

    private sealed class NetworkBuilder
    {
        public string Ssid { get; set; } = string.Empty;
        public string Bssid { get; set; } = string.Empty;
        public int Signal { get; set; }
        public string NetworkType { get; set; } = string.Empty;
        public string RadioType { get; set; } = string.Empty;
        public string Band { get; set; } = string.Empty;
        public int Channel { get; set; }
        public string Authentication { get; set; } = string.Empty;
        public string Encryption { get; set; } = string.Empty;

        public WifiAvailableNetwork ToModel() => new(
            Ssid,
            Bssid,
            Signal,
            NetworkType,
            RadioType,
            Band,
            Channel,
            Authentication,
            Encryption);
    }
}