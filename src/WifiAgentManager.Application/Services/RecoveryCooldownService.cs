using Microsoft.Extensions.Options;
using WifiAgentManager.Application.Interfaces;
using WifiAgentManager.Application.Options;

namespace WifiAgentManager.Application.Services;

public class RecoveryCooldownService : IRecoveryCooldownService
{
    private readonly WifiRecoveryOptions _options;
    private DateTime? _lastAttemptUtc;

    public RecoveryCooldownService(
        IOptions<WifiRecoveryOptions> options)
    {
        _options = options.Value;
    }

    public bool CanRecover()
    {
        if (_lastAttemptUtc is null)
            return true;

        return DateTime.UtcNow - _lastAttemptUtc.Value
            >= _options.Cooldown;
    }

    public void RegisterRecoveryAttempt()
    {
        _lastAttemptUtc = DateTime.UtcNow;
    }

    public void Reset()
    {
        _lastAttemptUtc = null;
    }
}