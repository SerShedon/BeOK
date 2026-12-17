using BeOk.Api.Domain;
using Microsoft.EntityFrameworkCore;

namespace BeOk.Api.Data;

public sealed class BeOkDbContext(DbContextOptions<BeOkDbContext> options) : DbContext(options)
{
    public DbSet<EnergyEvent> EnergyEvents => Set<EnergyEvent>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<EnergyEvent>();
        entity.ToTable("energy_events", table =>
        {
            table.HasCheckConstraint("ck_energy_events_kind", "\"Kind\" IN (1, 2)");
            table.HasCheckConstraint("ck_energy_events_impact", "\"Impact\" BETWEEN 1 AND 5");
            table.HasCheckConstraint("ck_energy_events_effort", "\"Effort\" IS NULL OR \"Effort\" BETWEEN 1 AND 5");
            table.HasCheckConstraint("ck_energy_events_effort_by_kind", "(\"Kind\" = 1 AND \"Effort\" IS NULL) OR (\"Kind\" = 2 AND \"Effort\" IS NOT NULL)");
        });
        entity.HasKey(item => item.Id);
        entity.Property(item => item.Kind)
            .HasConversion<short>()
            .HasColumnType("smallint")
            .IsRequired();
        entity.Property(item => item.Type).HasMaxLength(500).IsRequired();
        entity.Property(item => item.Context).HasMaxLength(500).IsRequired();
        entity.Property(item => item.CreatedAt).IsRequired();
        entity.HasIndex(item => item.CreatedAt);
    }
}
