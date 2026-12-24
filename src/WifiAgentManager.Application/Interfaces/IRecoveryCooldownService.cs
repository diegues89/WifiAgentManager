
namespace WifiAgentManager.Application.Interfaces;

public interface IRecoveryCooldownService
{
    // Failover: recuperar una conexión sin Internet.
    bool CanRecover();
    void RegisterRecoveryAttempt();
    void Reset();

    // Failback: volver a una red de mayor prioridad.
    bool CanAttemptFailback();
    void RegisterFailbackAttempt();
    void ResetFailback();
}
