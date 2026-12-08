using FileStoringService.Entity.Models;
using FileStoringService.Entity.ValueObjects;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FileStoringService.Infrastructure.Persistence.Configurations;

internal sealed class AssignmentConfiguration : IEntityTypeConfiguration<Assignment>
{
    public void Configure(EntityTypeBuilder<Assignment> b)
    {
        b.ToTable("assignments");
        b.HasKey(a => a.Id);
        b.Property(a => a.Id).HasColumnName("id").ValueGeneratedNever();

        b.Property(a => a.Code)
            .HasColumnName("code")
            .HasConversion(v => v.Value, db => new AssignmentCode(db))
            .HasMaxLength(32)
            .IsRequired();

        b.HasIndex(a => a.Code).IsUnique();

        b.Property(a => a.Title)
            .HasColumnName("title")
            .HasConversion(v => v.Value, db => new AssignmentTitle(db))
            .HasMaxLength(AssignmentTitle.MaxLength)
            .IsRequired();

        b.Property(a => a.CreatedAtUtc).HasColumnName("created_at_utc").IsRequired();
    }
}