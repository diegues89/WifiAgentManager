namespace WifiAgentManager.Application.Interfaces;

public interface IRecoveryCooldownService
{
    bool CanRecover();

    void RegisterRecoveryAttempt();

    void Reset();
}