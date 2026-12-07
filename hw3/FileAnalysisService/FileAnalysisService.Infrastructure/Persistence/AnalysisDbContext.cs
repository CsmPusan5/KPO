using FileAnalysisService.Entity.Abstractions;
using FileAnalysisService.Entity.Models;
using Microsoft.EntityFrameworkCore;

namespace FileAnalysisService.Infrastructure.Persistence;

public sealed class AnalysisDbContext : DbContext, IUnitOfWork
{
    public DbSet<BuildReport> BuildReports => Set<BuildReport>();

    public AnalysisDbContext(DbContextOptions<AnalysisDbContext> options)
        : base(options) { }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AnalysisDbContext).Assembly);
    }

    Task<int> IUnitOfWork.SaveChangesAsync(CancellationToken ct) => base.SaveChangesAsync(ct);
}