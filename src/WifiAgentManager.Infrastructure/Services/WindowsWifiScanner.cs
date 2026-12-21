using System.Diagnostics;
using WifiAgentManager.Application.Interfaces;
using WifiAgentManager.Application.Models;
using System.Globalization;
using System.Text;

namespace WifiAgentManager.Infrastructure.Services;

public class WindowsWifiScanner : IWifiScanner
{
    public async Task<WifiScanResult> ScanAsync(
        CancellationToken cancellationToken = default)
    {
        if (!OperatingSystem.IsWindows())
        {
            throw new PlatformNotSupportedException(
                "This scanner only works on Windows.");
        }
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);

        var windowsEncoding = Encoding.GetEncoding(
            CultureInfo.CurrentCulture.TextInfo.OEMCodePage);
        var startInfo = new ProcessStartInfo
        {
            FileName = "netsh.exe",
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            StandardOutputEncoding = windowsEncoding,
            StandardErrorEncoding = windowsEncoding
        };

        startInfo.ArgumentList.Add("wlan");
        startInfo.ArgumentList.Add("show");
        startInfo.ArgumentList.Add("networks");
        startInfo.ArgumentList.Add("mode=bssid");

        using var process = new Process
        {
            StartInfo = startInfo
        };

        process.Start();

        var outputTask = process.StandardOutput.ReadToEndAsync(
            cancellationToken);

        var errorTask = process.StandardError.ReadToEndAsync(
            cancellationToken);

        await process.WaitForExitAsync(cancellationToken);

        var output = await outputTask;
        var error = await errorTask;

        return new WifiScanResult(
            output,
            error,
            process.ExitCode,
            DateTime.UtcNow);
    }
}