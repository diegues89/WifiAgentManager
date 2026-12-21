using System.Diagnostics;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using WifiAgentManager.Application.Interfaces;
using WifiAgentManager.Application.Models;

namespace WifiAgentManager.Infrastructure.Services;

public class WindowsWifiConnectionProvider : IWifiConnectionProvider
{
    public async Task<WifiConnectionInfo> GetConnectionAsync(
        CancellationToken cancellationToken = default)
    {
        if (!OperatingSystem.IsWindows())
            throw new PlatformNotSupportedException(
                "This provider only works on Windows.");

        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);

        var encoding = Encoding.GetEncoding(
            CultureInfo.CurrentCulture.TextInfo.OEMCodePage);

        var startInfo = new ProcessStartInfo
        {
            FileName = "netsh.exe",
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            StandardOutputEncoding = encoding,
            StandardErrorEncoding = encoding
        };

        startInfo.ArgumentList.Add("wlan");
        startInfo.ArgumentList.Add("show");
        startInfo.ArgumentList.Add("interfaces");

        using var process = new Process { StartInfo = startInfo };

        process.Start();

        var outputTask = process.StandardOutput.ReadToEndAsync(cancellationToken);
        var errorTask = process.StandardError.ReadToEndAsync(cancellationToken);

        await process.WaitForExitAsync(cancellationToken);

        var output = await outputTask;
        var error = await errorTask;

        if (process.ExitCode != 0)
            throw new InvalidOperationException(
                $"Error consultando la conexión WiFi: {error}");

        return ParseOutput(output);
    }

    private static WifiConnectionInfo ParseOutput(string output)
    {
        var interfaceName = GetValue(output, @"Nombre de interfaz");
        var state = GetValue(output, @"Estado");

        var isConnected = string.Equals(
            state, "conectado", StringComparison.OrdinalIgnoreCase);

        if (!isConnected)
        {
            return new WifiConnectionInfo(
                false,
                interfaceName,
                null, null, null, null, null, null, null, null);
        }

        return new WifiConnectionInfo(
            true,
            interfaceName,
            GetValue(output, @"SSID"),
            GetValue(output, @"BSSID"),
            ParseInt(GetValue(output, @"Señal")),
            GetValue(output, @"Tipo de radio"),
            GetValue(output, @"Banda"),
            ParseInt(GetValue(output, @"Canal")),
            ParseDouble(GetValue(output, @"Velocidad recepción")),
            ParseDouble(GetValue(output, @"Velocidad transmisión")));
    }

    private static string GetValue(string output, string label)
    {
        var match = Regex.Match(
            output,
            @"^\s*" + label + @"\s*:\s*(.*?)\s*$",
            RegexOptions.Multiline | RegexOptions.IgnoreCase);

        return match.Success ? match.Groups[1].Value.Trim() : string.Empty;
    }

    private static int? ParseInt(string value)
    {
        var match = Regex.Match(value, @"\d+");

        return match.Success
            ? int.Parse(match.Value)
            : null;
    }

    private static double? ParseDouble(string value)
    {
        var match = Regex.Match(value, @"[\d]+(?:[.,]\d+)?");

        if (!match.Success)
            return null;

        return double.TryParse(
            match.Value.Replace(',', '.'),
            NumberStyles.Any,
            CultureInfo.InvariantCulture,
            out var result)
                ? result
                : null;
    }
}