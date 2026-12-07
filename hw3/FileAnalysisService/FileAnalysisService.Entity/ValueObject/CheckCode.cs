namespace FileAnalysisService.Entity.ValueObjects;

/// <summary>
/// Идентификатор проверки. Набор расширяемый - новые проверки добавляются сюда.
/// В БД хранится строкой (HasConversion), чтобы миграция при добавлении
/// нового значения была не нужна.
/// </summary>
public enum CheckCode
{
    /// <summary>Файл не пустой (size > 0).</summary>
    FileNotEmpty = 0,

    /// <summary>Размер в пределах лимита.</summary>
    FileSizeUnderLimit = 1,

    /// <summary>Файл — валидный ZIP-архив.</summary>
    IsZipArchive = 2,

    /// <summary>В архиве есть файлы помимо README.</summary>
    ArchiveHasNonReadmeFiles = 3,

    /// <summary>Найден манифест сборки (package.json / *.csproj / Cargo.toml / Makefile / ...).</summary>
    HasBuildManifest = 4,

    /// <summary>Найдена точка входа (main.* / Program.cs / index.* / ...).</summary>
    HasEntryPoint = 5
}