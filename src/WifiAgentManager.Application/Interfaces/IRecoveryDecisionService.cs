using WifiAgentManager.Application.Models;

namespace WifiAgentManager.Application.Interfaces;

public interface IRecoveryDecisionService
{
    RecoveryActionResult Decide(
        ConnectivityDiagnostic diagnostic);
}