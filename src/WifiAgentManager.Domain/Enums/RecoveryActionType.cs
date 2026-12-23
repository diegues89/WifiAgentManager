namespace WifiAgentManager.Domain.Enums;

public enum RecoveryActionType
{
    None = 0,

    ReconnectCurrentNetwork = 1,

    RestartWifiAdapter = 2,

    ConnectToNextNetwork = 3,

    RestartWlanService = 4
}