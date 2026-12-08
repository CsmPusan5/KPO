using FileStoringService.Entity.Models;
using FileStoringService.Entity.ValueObjects;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FileStoringService.Infrastructure.Persistence.Configurations;

internal sealed class ArtifactConfiguration : IEntityTypeConfiguration<Artifact>
{
    public void Configure(EntityTypeBuilder<Artifact> b)
    {
        b.ToTable("artifacts");
        b.HasKey(a => a.Id);
        b.Property(a => a.Id).HasColumnName("id").ValueGeneratedNever();

        b.Property(a => a.OriginalFileName)
            .HasColumnName("original_file_name")
            .HasConversion(v => v.Value, db => new FileName(db))
            .HasMaxLength(FileName.MaxLength)
            .IsRequired();

        b.Property(a => a.ContentType)
            .HasColumnName("content_type")
            .HasConversion(v => v.Value, db => new ContentType(db))
            .HasMaxLength(128)
            .IsRequired();

        b.Property(a => a.SizeBytes).HasColumnName("size_bytes").IsRequired();

        b.Property(a => a.StoragePath)
            .HasColumnName("storage_path")
            .HasConversion(v => v, db => db)
            .HasMaxLength(512)
            .IsRequired();

        b.Property(a => a.Sha256)
            .HasColumnName("sha256")
            .HasConversion(v => v.Value, db => new Sha256Hash(db))
            .HasMaxLength(64)
            .IsRequired();

        b.HasIndex(a => a.Sha256);

        b.Property(a => a.CreatedAtUtc).HasColumnName("created_at_utc").IsRequired();
    }
}