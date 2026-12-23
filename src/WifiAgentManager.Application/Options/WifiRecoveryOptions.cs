namespace WifiAgentManager.Application.Options;

public class WifiRecoveryOptions
{
    public TimeSpan Cooldown { get; set; } =
        TimeSpan.FromMinutes(2);
}