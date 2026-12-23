using WifiAgentManager.Domain.Enums;

namespace WifiAgentManager.Application.Models;

public record RecoveryActionResult(
    RecoveryActionType Action,
    bool Success,
    string Message,
    DateTime ExecutedAtUtc);