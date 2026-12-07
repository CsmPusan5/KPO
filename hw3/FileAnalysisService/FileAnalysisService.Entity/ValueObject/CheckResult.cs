namespace FileAnalysisService.Entity.ValueObjects;

/// <summary>
/// Результат одной проверки. <see cref="Message"/> - описание
/// для преподавателя, <see cref="Detail"/> - тех. детали, опционально.
/// </summary>
public sealed record CheckResult(
    CheckCode Code,
    CheckOutcome Outcome,
    string Message,
    string? Detail = null)
{
    // Провал именно этой проверки блокирует Passed-вердикт.
    public bool IsBlockingFailure =>
        Outcome == CheckOutcome.Failed && IsCritical(Code);

    // Определяет, критична ли проверка.
    private static bool IsCritical(CheckCode code) => code switch
    {
        CheckCode.FileNotEmpty        => true,
        CheckCode.FileSizeUnderLimit  => true,
        CheckCode.IsZipArchive        => true,
        CheckCode.ArchiveHasNonReadmeFiles => true,
        CheckCode.HasBuildManifest    => false,  // warning
        CheckCode.HasEntryPoint       => false,  // warning
        _ => false
    };
}