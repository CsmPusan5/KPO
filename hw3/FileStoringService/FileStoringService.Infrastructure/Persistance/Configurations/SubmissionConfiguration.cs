using FileStoringService.Entity.Models;
using FileStoringService.Entity.ValueObjects;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FileStoringService.Infrastructure.Persistence.Configurations;

internal sealed class SubmissionConfiguration : IEntityTypeConfiguration<Submission>
{
    public void Configure(EntityTypeBuilder<Submission> b)
    {
        b.ToTable("submissions");
        b.HasKey(s => s.Id);
        b.Property(s => s.Id).HasColumnName("id").ValueGeneratedNever();

        b.Property(s => s.AssignmentId).HasColumnName("assignment_id").IsRequired();
        b.Property(s => s.ArtifactId).HasColumnName("artifact_id").IsRequired();

        b.Property(s => s.StudentId)
            .HasColumnName("student_id")
            .HasConversion(v => v.Value, db => new StudentId(db))
            .HasMaxLength(32)
            .IsRequired();

        b.Property(s => s.StudentName)
            .HasColumnName("student_name")
            .HasConversion(v => v.Value, db => new StudentName(db))
            .HasMaxLength(StudentName.MaxLength)
            .IsRequired();

        b.Property(s => s.SubmittedAtUtc).HasColumnName("submitted_at_utc").IsRequired();

        // FK на уровне БД — без navigation-свойств (Entity остаётся чистым).
        b.HasOne<Assignment>().WithMany()
            .HasForeignKey(s => s.AssignmentId)
            .OnDelete(DeleteBehavior.Restrict);

        b.HasOne<Artifact>().WithMany()
            .HasForeignKey(s => s.ArtifactId)
            .OnDelete(DeleteBehavior.Restrict);

        b.HasIndex(s => s.AssignmentId);        // главный запрос: сводка по заданию
        b.HasIndex(s => new { s.AssignmentId, s.StudentId });  // «сдачи одного студента по ДЗ»
    }
}