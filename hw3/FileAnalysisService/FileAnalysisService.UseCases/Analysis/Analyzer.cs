using FileAnalysisService.Entity.Abstractions;
using FileAnalysisService.Entity.ValueObjects;

namespace FileAnalysisService.UseCases.Analysis;

public sealed class Analyzer : IFileAnalyzer
{
    private readonly IArchiveReader _reader;

    public Analyzer(IArchiveReader reader) => _reader = reader;

    public string Version => "1.0";

    private const long MaxFileSizeBytes = 100L << 20;

    private static readonly string[] BuildManifests =
    {
        "package.json", "Cargo.toml", "go.mod", "pom.xml",
        "build.gradle", "build.gradle.kts", "Makefile", "CMakeLists.txt",
        "pyproject.toml", "setup.py", "requirements.txt",
        "composer.json", "Gemfile", "mix.exs",
        "*.csproj", "*.fsproj", "*.sln", "*.vbproj"
    };

    private static readonly string[] EntryPointFiles =
    {
        "Program.cs", "Main.cs",
        "main.c", "main.cpp", "main.cc", "main.java", "main.go", "main.rs", "main.py",
        "index.js", "index.ts", "index.tsx", "app.py", "app.js", "app.ts"
    };

    private static readonly string[] MetaFileNames =
    {
        "LICENSE", "CHANGELOG.md", ".gitignore", ".gitattributes", ".gitkeep"
    };

    public async Task<(IReadOnlyList<CheckResult> Checks, TimeSpan Duration)> AnalyzeAsync(
        Stream content, long sizeBytes, string originalFileName, CancellationToken ct)
    {
        var sw = System.Diagnostics.Stopwatch.StartNew();
        var checks = new List<CheckResult>();

        // Размер
        if (sizeBytes <= 0)
        {
            checks.Add(new CheckResult(CheckCode.FileNotEmpty, CheckOutcome.Failed,
                "Файл пустой", "Размер 0 байт"));
            sw.Stop();
            return (checks, sw.Elapsed);
        }
        checks.Add(new CheckResult(CheckCode.FileNotEmpty, CheckOutcome.Passed,
            $"Файл не пустой ({sizeBytes} байт)"));

        if (sizeBytes > MaxFileSizeBytes)
        {
            checks.Add(new CheckResult(CheckCode.FileSizeUnderLimit, CheckOutcome.Failed,
                "Файл превышает лимит", $"{sizeBytes} > {MaxFileSizeBytes} байт"));
            sw.Stop();
            return (checks, sw.Elapsed);
        }
        checks.Add(new CheckResult(CheckCode.FileSizeUnderLimit, CheckOutcome.Passed,
            "Размер в пределах лимита"));

        var listing = await _reader.ReadAsync(content, originalFileName, ct);

        // Архив
        if (listing.IsArchive)
        {
            checks.Add(new CheckResult(CheckCode.IsZipArchive, CheckOutcome.Passed,
                "Валидный ZIP-архив", $"{listing.FilePaths.Count} файлов"));

            var meaningful = listing.FilePaths.Where(p => !IsMetaFile(p)).ToList();
            if (meaningful.Count == 0)
            {
                checks.Add(new CheckResult(CheckCode.ArchiveHasNonReadmeFiles, CheckOutcome.Failed,
                    "Архив содержит только README и/или служебные файлы",
                    listing.FilePaths.Count == 0
                        ? "Архив пустой"
                        : $"Файлы: {string.Join(", ", listing.FilePaths.Take(10))}"));
            }
            else
            {
                checks.Add(new CheckResult(CheckCode.ArchiveHasNonReadmeFiles, CheckOutcome.Passed,
                    $"Содержит {meaningful.Count} содержательных файлов"));
            }
        }
        else
        {
            checks.Add(new CheckResult(CheckCode.IsZipArchive, CheckOutcome.Skipped,
                "Не ZIP-архив — анализ как одиночного файла", originalFileName));
            checks.Add(new CheckResult(CheckCode.ArchiveHasNonReadmeFiles, CheckOutcome.Skipped,
                "Не применимо для одиночного файла"));
        }

        // Манифесты
        var manifests = listing.FilePaths.Where(IsManifest).ToList();
        checks.Add(manifests.Count == 0
            ? new CheckResult(CheckCode.HasBuildManifest, CheckOutcome.Warning,
                "Не найден манифест сборки",
                "Ожидался один из: " + string.Join(", ", BuildManifests.Take(8)) + " ...")
            : new CheckResult(CheckCode.HasBuildManifest, CheckOutcome.Passed,
                "Найден манифест сборки", string.Join(", ", manifests.Take(5))));

        // Точки входа
        var entryPoints = listing.FilePaths.Where(IsEntryPoint).ToList();
        checks.Add(entryPoints.Count == 0
            ? new CheckResult(CheckCode.HasEntryPoint, CheckOutcome.Warning,
                "Не найдена точка входа",
                "Ожидался один из: " + string.Join(", ", EntryPointFiles.Take(8)) + " ...")
            : new CheckResult(CheckCode.HasEntryPoint, CheckOutcome.Passed,
                "Найдена точка входа", string.Join(", ", entryPoints.Take(5))));

        sw.Stop();
        return (checks, sw.Elapsed);
    }

    // Отсечение метафайлов
    private static bool IsMetaFile(string path)
    {
        var name = Path.GetFileName(path);
        if (string.IsNullOrEmpty(name)) return false;

        if (name.StartsWith("README", StringComparison.OrdinalIgnoreCase)) return true;
        if (name.StartsWith("LICENSE", StringComparison.OrdinalIgnoreCase)) return true;
        return MetaFileNames.Any(m => m.Equals(name, StringComparison.OrdinalIgnoreCase));
    }

    private static bool IsManifest(string path)
    {
        var name = Path.GetFileName(path);
        foreach (var pattern in BuildManifests)
        {
            if (pattern.StartsWith("*."))
            {
                if (name.EndsWith(pattern[1..], StringComparison.OrdinalIgnoreCase))
                    return true;
            }
            else if (name.Equals(pattern, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }
        return false;
    }

    private static bool IsEntryPoint(string path)
    {
        var name = Path.GetFileName(path);
        return EntryPointFiles.Any(p => name.Equals(p, StringComparison.OrdinalIgnoreCase));
    }
}