using Microsoft.EntityFrameworkCore;
using MiniNpx.Domain.Entities;

namespace MiniNpx.Infrastructure.Persistence;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<ProcessingRun> ProcessingRuns => Set<ProcessingRun>();
    public DbSet<Sample> Samples => Set<Sample>();
    public DbSet<Assay> Assays => Set<Assay>();
    public DbSet<Measurement> Measurements => Set<Measurement>();
    public DbSet<QcRule> QcRules => Set<QcRule>();
    public DbSet<QcResult> QcResults => Set<QcResult>();
    public DbSet<ProcessingEvent> ProcessingEvents => Set<ProcessingEvent>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var mb = modelBuilder.Entity<ProcessingRun>();
        mb.ToTable("ProcessingRuns");
        mb.HasKey(r => r.RunId);
        mb.Property(r => r.RunName).HasMaxLength(200).IsRequired();
        mb.Property(r => r.SourceFileName).HasMaxLength(500).IsRequired();
        mb.Property(r => r.Status).HasConversion<string>().HasMaxLength(20);
        mb.Property(r => r.RulesetVersion).HasMaxLength(20).IsRequired();
        mb.HasIndex(r => new { r.RunName, r.ImportedAt });
        mb.HasMany(r => r.Samples).WithOne(s => s.Run!).HasForeignKey(s => s.RunId).OnDelete(DeleteBehavior.Cascade);
        mb.HasMany(r => r.Measurements).WithOne().HasForeignKey(m => m.RunId).OnDelete(DeleteBehavior.Cascade);
        mb.HasMany(r => r.QcResults).WithOne().HasForeignKey(q => q.RunId).OnDelete(DeleteBehavior.Cascade);
        mb.HasMany(r => r.Events).WithOne().HasForeignKey(e => e.RunId).OnDelete(DeleteBehavior.Cascade);

        var sb = modelBuilder.Entity<Sample>();
        sb.ToTable("Samples");
        sb.HasKey(s => s.SampleId);
        sb.Property(s => s.SampleExternalId).HasColumnName("ExternalId").HasMaxLength(100).IsRequired();
        sb.Property(s => s.SampleType).HasMaxLength(20).IsRequired();
        sb.HasIndex(s => new { s.RunId, s.SampleExternalId }).IsUnique();

        var ab = modelBuilder.Entity<Assay>();
        ab.ToTable("Assays");
        ab.HasKey(a => a.AssayId);
        ab.Property(a => a.ProteinId).HasMaxLength(50).IsRequired();
        ab.Property(a => a.ProteinName).HasMaxLength(200).IsRequired();
        ab.HasIndex(a => a.ProteinId).IsUnique();

        var msb = modelBuilder.Entity<Measurement>();
        msb.ToTable("Measurements");
        msb.HasKey(m => m.MeasurementId);
        msb.Property(m => m.RawValue).HasColumnType("decimal(18,6)");
        msb.Property(m => m.ExtensionControlValue).HasColumnType("decimal(18,6)");
        msb.Property(m => m.PlateControlValue).HasColumnType("decimal(18,6)");
        msb.Property(m => m.NormalizedValue).HasColumnType("decimal(18,6)");
        msb.HasIndex(m => new { m.RunId, m.SampleId, m.AssayId });
        msb.HasOne(m => m.Sample).WithMany().HasForeignKey(m => m.SampleId).OnDelete(DeleteBehavior.NoAction);
        msb.HasOne(m => m.Assay).WithMany().HasForeignKey(m => m.AssayId).OnDelete(DeleteBehavior.NoAction);

        var qb = modelBuilder.Entity<QcRule>();
        qb.ToTable("QcRules");
        qb.HasKey(q => q.QcRuleId);
        qb.Property(q => q.RuleCode).HasMaxLength(20).IsRequired();
        qb.Property(q => q.Version).HasMaxLength(20).IsRequired();
        qb.Property(q => q.Severity).HasConversion<string>().HasMaxLength(10);
        qb.Property(q => q.Threshold).HasColumnType("decimal(18,6)");
        qb.HasIndex(q => new { q.RuleCode, q.Version }).IsUnique();

        var qrb = modelBuilder.Entity<QcResult>();
        qrb.ToTable("QcResults");
        qrb.HasKey(q => q.QcResultId);
        qrb.Property(q => q.Status).HasConversion<string>().HasMaxLength(10);
        qrb.Property(q => q.ObservedValue).HasColumnType("decimal(18,6)");
        qrb.Property(q => q.Message).HasMaxLength(1000).IsRequired();
        qrb.HasIndex(q => new { q.RunId, q.Status });
        qrb.HasOne(q => q.Measurement).WithMany().HasForeignKey(q => q.MeasurementId).OnDelete(DeleteBehavior.NoAction);
        qrb.HasOne(q => q.Rule).WithMany().HasForeignKey(q => q.RuleId).OnDelete(DeleteBehavior.NoAction);

        var eb = modelBuilder.Entity<ProcessingEvent>();
        eb.ToTable("ProcessingEvents");
        eb.HasKey(e => e.EventId);
        eb.Property(e => e.Step).HasConversion<string>().HasMaxLength(20);
        eb.Property(e => e.Status).HasMaxLength(20).IsRequired();
        eb.Property(e => e.Message).HasMaxLength(2000).IsRequired();
        eb.HasIndex(e => new { e.RunId, e.Timestamp });

        base.OnModelCreating(modelBuilder);
    }
}
