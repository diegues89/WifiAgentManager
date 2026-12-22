namespace WifiAgentManager.Domain.Entities;

public class WifiIncident
{
    private WifiIncident() { }

    public WifiIncident(
        string? connectedSsid,
        string status)
    {
        Id = Guid.NewGuid();
        InitialSsid = connectedSsid;
        LastSsid = connectedSsid;
        Status = status;
        StartedAtUtc = DateTime.UtcNow;
        LastObservedAtUtc = StartedAtUtc;
        FailureCount = 1;
        IsResolved = false;
    }

    public Guid Id { get; private set; }

    public string? InitialSsid { get; private set; }

    public string? LastSsid { get; private set; }

    public string Status { get; private set; } = string.Empty;

    public DateTime StartedAtUtc { get; private set; }

    public DateTime LastObservedAtUtc { get; private set; }

    public DateTime? EndedAtUtc { get; private set; }

    public int FailureCount { get; private set; }

    public bool IsResolved { get; private set; }

    public void RegisterFailure(string? connectedSsid, string status)
    {
        if (IsResolved)
            throw new InvalidOperationException(
                "No se puede actualizar un incidente resuelto.");

        LastSsid = connectedSsid;
        Status = status;
        LastObservedAtUtc = DateTime.UtcNow;
        FailureCount++;
    }

    public void Resolve()
    {
        if (IsResolved)
            return;

        EndedAtUtc = DateTime.UtcNow;
        LastObservedAtUtc = EndedAtUtc.Value;
        IsResolved = true;
    }
}