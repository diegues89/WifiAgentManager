using WifiAgentManager.Domain.Entities;

namespace WifiAgentManager.Tests.Domain;

public class WifiIncidentTests
{
    [Fact]
    public void Constructor_ShouldCreateOpenIncident()
    {
        // Arrange
        var ssid = "Wi-Fi SOLA";
        var status = "InternetUnavailable";

        // Act
        var incident = new WifiIncident(ssid, status);

        // Assert
        Assert.NotEqual(Guid.Empty, incident.Id);
        Assert.Equal(ssid, incident.InitialSsid);
        Assert.Equal(ssid, incident.LastSsid);
        Assert.Equal(status, incident.Status);
        Assert.False(incident.IsResolved);
        Assert.Null(incident.EndedAtUtc);
        Assert.Equal(1, incident.FailureCount);
    }

    [Fact]
    public void RegisterFailure_ShouldUpdateExistingIncident()
    {
        // Arrange
        var incident = new WifiIncident(
            "Wi-Fi SOLA",
            "InternetUnavailable");

        // Act
        incident.RegisterFailure(
            "Wi-Fi SOLA_5G",
            "DnsFailure");

        // Assert
        Assert.Equal("Wi-Fi SOLA", incident.InitialSsid);
        Assert.Equal("Wi-Fi SOLA_5G", incident.LastSsid);
        Assert.Equal("DnsFailure", incident.Status);
        Assert.Equal(2, incident.FailureCount);
        Assert.False(incident.IsResolved);
    }

    [Fact]
    public void Resolve_ShouldCloseIncident()
    {
        // Arrange
        var incident = new WifiIncident(
            "Wi-Fi SOLA",
            "InternetUnavailable");

        // Act
        incident.Resolve();

        // Assert
        Assert.True(incident.IsResolved);
        Assert.NotNull(incident.EndedAtUtc);
    }

    [Fact]
    public void RegisterFailure_AfterResolve_ShouldThrowException()
    {
        // Arrange
        var incident = new WifiIncident(
            "Wi-Fi SOLA",
            "InternetUnavailable");

        incident.Resolve();

        // Act
        var action = () => incident.RegisterFailure(
            "Wi-Fi SOLA",
            "DnsFailure");

        // Assert
        Assert.Throws<InvalidOperationException>(action);
    }
}