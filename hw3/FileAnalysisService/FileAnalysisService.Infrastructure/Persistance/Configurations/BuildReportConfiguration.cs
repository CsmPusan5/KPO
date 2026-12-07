using FileAnalysisService.Entity.Models;
using FileAnalysisService.Entity.ValueObjects;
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

        // Главный запрос: сводка преподавателя по заданию.
        b.HasIndex(r => r.AssignmentId);

        // "Покажи мне только красные по заданию".
        b.HasIndex(r => new { r.AssignmentId, r.IsSuccessful });

        // Проверки в отдельной таблице
        var checks = b.OwnsMany(r => r.Checks, cb =>
        {
            cb.ToTable("build_report_checks");
            cb.Property<int>("id").HasColumnName("id").ValueGeneratedOnAdd();
            cb.HasKey("id");
            cb.WithOwner().HasForeignKey("report_id");

            cb.Property(c => c.Code)
                .HasColumnName("code")
                .HasConversion<string>()
                .HasMaxLength(64)
                .IsRequired();

            cb.Property(c => c.Outcome)
                .HasColumnName("outcome")
                .HasConversion<string>()
                .HasMaxLength(16)
                .IsRequired();

            cb.Property(c => c.Message)
                .HasColumnName("message")
                .HasMaxLength(512)
                .IsRequired();

            cb.Property(c => c.Detail)
                .HasColumnName("detail")
                .HasMaxLength(2048);

            // Один CheckCode не должен встречаться дважды в отчёте.
            cb.HasIndex("report_id", "code").IsUnique();
        });

        checks.UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}