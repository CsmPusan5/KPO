using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace FileAnalysisService.Infrastructure.Persistence;

internal sealed class DesignTimeDbContextFactory
    : IDesignTimeDbContextFactory<AnalysisDbContext>
{
    public AnalysisDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<AnalysisDbContext>()
            .UseNpgsql("Host=localhost;Database=analysis;Username=analysis;Password=analysis")
            .Options;
        return new AnalysisDbContext(options);
    }
}   