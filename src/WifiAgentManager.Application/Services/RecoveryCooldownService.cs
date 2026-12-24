
using Microsoft.Extensions.Options;
using WifiAgentManager.Application.Interfaces;
using WifiAgentManager.Application.Options;

namespace WifiAgentManager.Application.Services;

public class RecoveryCooldownService : IRecoveryCooldownService
{
    private readonly WifiRecoveryOptions _options;

    private DateTime? _lastRecoveryAttemptUtc;
    private DateTime? _lastFailbackAttemptUtc;

    private readonly object _lock = new();

    public RecoveryCooldownService(
        IOptions<WifiRecoveryOptions> options)
    {
        _options = options.Value;
    }

    public bool CanRecover()
    {
        lock (_lock)
        {
            return _lastRecoveryAttemptUtc is null ||
                DateTime.UtcNow - _lastRecoveryAttemptUtc.Value
                >= _options.Cooldown;
        }
    }

    public void RegisterRecoveryAttempt()
    {
        lock (_lock)
        {
            _lastRecoveryAttemptUtc = DateTime.UtcNow;
        }
    }

    public void Reset()
    {
        lock (_lock)
        {
            _lastRecoveryAttemptUtc = null;
        }
    }

    public bool CanAttemptFailback()
    {
        lock (_lock)
        {
            return _lastFailbackAttemptUtc is null ||
                DateTime.UtcNow - _lastFailbackAttemptUtc.Value
                >= _options.Cooldown;
        }
    }

    public void RegisterFailbackAttempt()
    {
        lock (_lock)
        {
            _lastFailbackAttemptUtc = DateTime.UtcNow;
        }
    }

    public void ResetFailback()
    {
        lock (_lock)
        {
            _lastFailbackAttemptUtc = null;
        }
    }
}
