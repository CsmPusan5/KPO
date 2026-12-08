namespace FileAnalysisService.Entity.ValueObjects;

/// <summary>
/// Результат одной проверки. <see cref="Warning"/> не влияет на итоговый вердикт,
/// <see cref="Skipped"/> - проверка не применима.
/// </summary>
public enum CheckOutcome
{
    Passed = 0,
    Failed = 1,
    Warning = 2,
    Skipped = 3
}