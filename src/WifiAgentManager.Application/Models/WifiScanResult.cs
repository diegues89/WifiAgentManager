namespace WifiAgentManager.Application.Models;

public record WifiScanResult(
    string Output,
    string Error,
    int ExitCode,
    DateTime ScannedAtUtc);