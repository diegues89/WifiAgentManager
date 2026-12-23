using WifiAgentManager.Application.Interfaces;
using WifiAgentManager.Application.Models;
using WifiAgentManager.Domain.Enums;

namespace WifiAgentManager.Application.Services;

public class RecoveryDecisionService : IRecoveryDecisionService
{
    public RecoveryActionResult Decide(
        ConnectivityDiagnostic diagnostic)
    {
        var action = RecoveryActionType.None;
        var message = "La conexión funciona correctamente. No se requiere recuperación.";

        if (!diagnostic.IsWifiConnected)
        {
            action = RecoveryActionType.RestartWifiAdapter;
            message = "El WiFi está desconectado. Se recomienda reiniciar el adaptador.";
        }
        else if (diagnostic.IsInternetAvailable == false)
        {
            if (diagnostic.IsDnsWorking == false)
            {
                message = "Se detectó un problema DNS. Se recomienda revisar la resolución de nombres antes de cambiar de red.";
            }
            else if (diagnostic.IsGatewayReachable == false)
            {
                action = RecoveryActionType.ConnectToNextNetwork;
                message = "No se alcanza el gateway. Se recomienda probar otra red.";
            }
            else
            {
                action = RecoveryActionType.ConnectToNextNetwork;
                message = "No hay acceso a Internet. Se recomienda probar otra red.";
            }
        }
        else if (diagnostic.IsInternetAvailable == true)
        {
            message = "Internet disponible. No se requiere recuperación.";
        }
        else
        {
            message = "El diagnóstico no es concluyente. No se ejecutará ninguna acción.";
        }

        return new RecoveryActionResult(
            action,
            false,
            message,
            DateTime.UtcNow);
    }
}