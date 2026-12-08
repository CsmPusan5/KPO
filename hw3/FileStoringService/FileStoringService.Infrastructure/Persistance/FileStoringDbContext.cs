using FileStoringService.Entity.Abstractions;
using FileStoringService.Entity.Models;
using Microsoft.EntityFrameworkCore;

namespace FileStoringService.Infrastructure.Persistence;

public sealed class FileStoringDbContext : DbContext, IUnitOfWork
{
    public DbSet<Assignment> Assignments => Set<Assignment>();
    public DbSet<Artifact> Artifacts => Set<Artifact>();
    public DbSet<Submission> Submissions => Set<Submission>();

    public FileStoringDbContext(DbContextOptions<FileStoringDbContext> options)
        : base(options) { }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(FileStoringDbContext).Assembly);
    }

    // Явная реализация IUnitOfWork — UseCases видят только метод, не весь DbContext.
    Task<int> IUnitOfWork.SaveChangesAsync(CancellationToken ct) => base.SaveChangesAsync(ct);
}