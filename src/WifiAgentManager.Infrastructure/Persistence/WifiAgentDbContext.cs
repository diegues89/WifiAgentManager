using Microsoft.EntityFrameworkCore;
using WifiAgentManager.Domain.Entities;

namespace WifiAgentManager.Infrastructure.Persistence;

public class WifiAgentDbContext : DbContext
{
    public WifiAgentDbContext(
        DbContextOptions<WifiAgentDbContext> options)
        : base(options)
    {
    }

    public DbSet<WifiNetwork> WifiNetworks => Set<WifiNetwork>();
    public DbSet<ConnectivityCheck> ConnectivityChecks => Set<ConnectivityCheck>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<WifiNetwork>(entity =>
        {
            entity.ToTable("WifiNetworks");

            entity.HasKey(x => x.Id);

            entity.Property(x => x.Ssid)
                .IsRequired()
                .HasMaxLength(100);

            entity.Property(x => x.RouterName)
                .IsRequired()
                .HasMaxLength(100);

            entity.Property(x => x.ProviderName)
                .IsRequired()
                .HasMaxLength(100);

            entity.Property(x => x.Band)
                .IsRequired();

            entity.Property(x => x.Priority)
                .IsRequired();

            entity.HasIndex(x => x.Ssid)
                .IsUnique();
        });
        modelBuilder.Entity<ConnectivityCheck>(entity =>
        {
            entity.ToTable("ConnectivityChecks");

            entity.HasKey(x => x.Id);

            entity.Property(x => x.ConnectedSsid)
                .HasMaxLength(100);

            entity.Property(x => x.GatewayAddress)
                .HasMaxLength(50);

            entity.Property(x => x.Status)
                .IsRequired()
                .HasMaxLength(50);

            entity.Property(x => x.CheckedAtUtc)
                .IsRequired();

            entity.HasIndex(x => x.CheckedAtUtc);
        });
    }
}