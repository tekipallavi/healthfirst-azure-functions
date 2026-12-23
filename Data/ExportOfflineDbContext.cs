using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore;
using healthfirst_azure_functions.Data.Entities;

namespace healthfirst_azure_functions.Data;

public partial class ExportOfflineDbContext : DbContext
{
    public ExportOfflineDbContext(DbContextOptions<ExportOfflineDbContext> options)
        : base(options)
    {
    }

    public virtual DbSet<ExportOfflineRequest> ExportOfflineRequests { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<ExportOfflineRequest>(entity =>
        {
            entity.HasKey(e => e.ExportId).HasName("PK_exportoffline");

            entity.ToTable("ExportOfflineRequests", "exports");

            entity.Property(e => e.ExportId).ValueGeneratedNever();
            entity.Property(e => e.CreatedTime).HasDefaultValueSql("(sysutcdatetime())", "export_time");
            entity.Property(e => e.ExportStatus)
                .HasMaxLength(100)
                .HasDefaultValue("Queued", "export_status");
            entity.Property(e => e.ExportType).HasMaxLength(100);
        });

        OnModelCreatingPartial(modelBuilder);
    }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
}
