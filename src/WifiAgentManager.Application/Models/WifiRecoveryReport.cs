using WifiAgentManager.Application.Models;

namespace WifiAgentManager.Application.Models;

public record WifiRecoveryReport(
    ConnectivityDiagnostic InitialDiagnostic,
    ConnectivityDiagnostic? FinalDiagnostic,
    IReadOnlyList<RecoveryActionResult> Actions,
    bool Recovered,
    string Message,
    DateTime CompletedAtUtc);