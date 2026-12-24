using Microsoft.EntityFrameworkCore;
using WifiAgentManager.Infrastructure.Persistence;
using WifiAgentManager.Application.Interfaces;
using WifiAgentManager.Infrastructure.Repositories;
using WifiAgentManager.Application.Services;
using WifiAgentManager.Infrastructure.Services;
using WifiAgentManager.Infrastructure.Services.Background;
using WifiAgentManager.Application.Options;
using WifiAgentManager.Application.Interfaces;
using WifiAgentManager.Application.Services;


var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi


builder.Services.AddDbContext<WifiAgentDbContext>(options =>
{
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("DefaultConnection"));
});
builder.Services.AddScoped<
    IWifiNetworkRepository,
    WifiNetworkRepository>();
builder.Services.AddScoped<WifiNetworkService>();
builder.Services.AddScoped<IWifiScanner, WindowsWifiScanner>();
builder.Services.AddScoped<IWifiScanParser, WindowsWifiScanParser>();
builder.Services.AddScoped<WifiNetworkMonitorService>();
builder.Services.AddScoped<
    IWifiConnectionProvider,
    WindowsWifiConnectionProvider>();
builder.Services.AddScoped<
    IConnectivityChecker,
    WindowsConnectivityChecker>();
builder.Services.AddScoped<
    IConnectivityCheckRepository,
    ConnectivityCheckRepository>();

builder.Services.AddScoped<ConnectivityDiagnosticService>();    
builder.Services.AddScoped<
    IWifiIncidentRepository,
    WifiIncidentRepository>();
builder.Services.AddScoped<
    IRecoveryDecisionService,
    RecoveryDecisionService>();
builder.Services.AddScoped<WifiIncidentService>();
builder.Services.AddScoped<
    IWifiRecoveryExecutor,
    WindowsWifiRecoveryExecutor>();
builder.Services.AddScoped<
    IWifiRecoveryCoordinator,
    WifiRecoveryCoordinator>();
builder.Services.AddEndpointsApiExplorer();

builder.Services.AddSwaggerGen();

builder.Services.AddHttpClient("ConnectivityCheck", client =>
{
    client.Timeout = TimeSpan.FromSeconds(5);
});
builder.Services.AddHostedService<WifiMonitoringWorker>();
builder.Services.Configure<WifiRecoveryOptions>(
    builder.Configuration.GetSection("WifiRecovery"));
builder.Services.Configure<WifiHomeOptions>(
    builder.Configuration.GetSection("WifiHome"));
builder.Services.AddSingleton<
    IRecoveryCooldownService,
    RecoveryCooldownService>();
var app = builder.Build();
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}


using (var scope = app.Services.CreateScope())
{
    var wifiNetworkService = scope.ServiceProvider
        .GetRequiredService<WifiNetworkService>();

    await wifiNetworkService.InitializeDefaultsAsync();
}



app.UseHttpsRedirection();

var summaries = new[]
{
    "Freezing", "Bracing", "Chilly", "Cool", "Mild", "Warm", "Balmy", "Hot", "Sweltering", "Scorching"
};


// Api api/networks
app.MapGet("/api/networks", async (
    WifiNetworkService service,
    CancellationToken cancellationToken) =>
{
    var networks = await service.GetAllAsync(cancellationToken);

    return Results.Ok(networks);
})
.WithName("GetWifiNetworks")
.WithTags("WiFi Networks");

app.MapGet("/api/wifi/scan", async (
    IWifiScanner scanner,
    CancellationToken cancellationToken) =>
{
    var result = await scanner.ScanAsync(cancellationToken);

    return Results.Ok(result);
})
.WithName("ScanWifiNetworks")
.WithTags("WiFi");

app.MapGet("/api/wifi/available-networks", async (
    IWifiScanner scanner,
    IWifiScanParser parser,
    CancellationToken cancellationToken) =>
{
    var scan = await scanner.ScanAsync(cancellationToken);

    if (scan.ExitCode != 0)
    {
        return Results.Problem(
            detail: scan.Error,
            statusCode: StatusCodes.Status502BadGateway);
    }

    var networks = parser.Parse(scan.Output);

    return Results.Ok(networks);
})
.WithName("GetAvailableWifiNetworks")
.WithTags("WiFi");

app.MapGet("/api/wifi/status", async (
    WifiNetworkMonitorService service,
    CancellationToken cancellationToken) =>
{
    var status = await service.GetStatusAsync(cancellationToken);

    return Results.Ok(status);
})
.WithName("GetWifiStatus")
.WithTags("WiFi");

app.MapGet("/api/wifi/connection", async (
    IWifiConnectionProvider provider,
    CancellationToken cancellationToken) =>
{
    var connection = await provider.GetConnectionAsync(
        cancellationToken);

    return Results.Ok(connection);
})
.WithName("GetWifiConnection")
.WithTags("WiFi");


app.MapGet("/api/wifi/diagnostic", async (
    ConnectivityDiagnosticService service,
    CancellationToken cancellationToken) =>
{
    var diagnostic = await service.DiagnoseAndSaveAsync(
        cancellationToken);

    return Results.Ok(diagnostic);
})
.WithName("GetConnectivityDiagnostic")
.WithTags("WiFi");

app.MapGet("/api/wifi/diagnostic/history", async (
    ConnectivityDiagnosticService service,
    int take = 50,
    CancellationToken cancellationToken = default) =>
{
    if (take < 1 || take > 500)
        return Results.BadRequest("Take debe estar entre 1 y 500.");

    var history = await service.GetHistoryAsync(
        take, cancellationToken);

    return Results.Ok(history);
})
.WithName("GetConnectivityHistory")
.WithTags("WiFi");

//EndPoint Incidentes WiFi
app.MapGet("/api/wifi/incidents", async (
    WifiIncidentService service,
    int take = 50,
    CancellationToken cancellationToken = default) =>
{
    if (take < 1 || take > 500)
        return Results.BadRequest(
            "Take debe estar entre 1 y 500.");

    var incidents = await service.GetHistoryAsync(
        take, cancellationToken);

    return Results.Ok(incidents);
})
.WithName("GetWifiIncidents")
.WithTags("WiFi Incidents");

app.Run();

record WeatherForecast(DateOnly Date, int TemperatureC, string? Summary)
{
    public int TemperatureF => 32 + (int)(TemperatureC / 0.5556);
}
