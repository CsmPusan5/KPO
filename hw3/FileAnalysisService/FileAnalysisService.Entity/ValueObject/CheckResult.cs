namespace FileAnalysisService.Entity.ValueObjects;

/// <summary>
/// Результат одной проверки. <see cref="Message"/> - описание
/// для преподавателя, <see cref="Detail"/> - тех. детали, опционально.
/// </summary>
public sealed class CheckResult
{
    public CheckCode Code { get; set; }
    public CheckOutcome Outcome { get; set; }
    public string Message { get; set; } = null!;
    public string? Detail { get; set; }

    private CheckResult() { }

    public CheckResult(CheckCode code, CheckOutcome outcome, string message, string? detail = null)
    {
        Code = code;
        Outcome = outcome;
        Message = message;
        Detail = detail;
    }

    public bool IsBlockingFailure => Outcome == CheckOutcome.Failed && IsCritical(Code);

    private static bool IsCritical(CheckCode code) => code switch
    {
        CheckCode.FileNotEmpty => true,
        CheckCode.FileSizeUnderLimit => true,
        CheckCode.IsZipArchive => true,
        CheckCode.ArchiveHasNonReadmeFiles => true,
        _ => false
    };
}