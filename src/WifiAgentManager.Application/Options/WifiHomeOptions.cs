namespace WifiAgentManager.Application.Options;

public class WifiHomeOptions
{
    public TimeSpan GracePeriod { get; set; } =
        TimeSpan.FromMinutes(5);
}