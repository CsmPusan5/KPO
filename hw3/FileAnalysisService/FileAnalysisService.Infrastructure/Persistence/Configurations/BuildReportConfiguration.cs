using FileAnalysisService.Entity.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FileAnalysisService.Infrastructure.Persistence.Configurations;

internal sealed class BuildReportConfiguration : IEntityTypeConfiguration<BuildReport>
{
    public void Configure(EntityTypeBuilder<BuildReport> b)
    {
        b.ToTable("build_reports");
        b.HasKey(r => r.Id);
        b.Property(r => r.Id).HasColumnName("id").ValueGeneratedNever();

        b.Property(r => r.SubmissionId).HasColumnName("submission_id");
        b.Property(r => r.ArtifactId).HasColumnName("artifact_id");
        b.Property(r => r.AssignmentId).HasColumnName("assignment_id");
        b.Property(r => r.StudentId).HasColumnName("student_id").HasMaxLength(32);
        b.Property(r => r.StudentName).HasColumnName("student_name").HasMaxLength(200);
        b.Property(r => r.OriginalFileName).HasColumnName("original_file_name").HasMaxLength(255);
        b.Property(r => r.FileSizeBytes).HasColumnName("file_size_bytes");
        b.Property(r => r.IsSuccessful).HasColumnName("is_successful");
        b.Property(r => r.AnalyzerVersion).HasColumnName("analyzer_version").HasMaxLength(16);
        b.Property(r => r.Duration).HasColumnName("duration");
        b.Property(r => r.CreatedAtUtc).HasColumnName("created_at_utc");

        // Идемпотентность: один отчёт на SubmissionId.
        b.HasIndex(r => r.SubmissionId).IsUnique();

        // Сводка преподавателя по заданию.
        b.HasIndex(r => r.AssignmentId);
        b.HasIndex(r => new { r.AssignmentId, r.IsSuccessful });

        // Чеки — owned collection в отдельной таблице.
        b.OwnsMany(r => r.Checks, cb =>
        {
            cb.ToTable("build_report_checks");
            cb.WithOwner().HasForeignKey("report_id");

            cb.Property<int>("id").ValueGeneratedOnAdd();
            cb.HasKey("id");

            cb.Property(c => c.Code)
                .HasConversion<string>()
                .HasMaxLength(64)
                .IsRequired();

            cb.Property(c => c.Outcome)
                .HasConversion<string>()
                .HasMaxLength(16)
                .IsRequired();

            cb.Property(c => c.Message)
                .HasMaxLength(512)
                .IsRequired();

            cb.Property(c => c.Detail)
                .HasMaxLength(2048);
        });
    }
}