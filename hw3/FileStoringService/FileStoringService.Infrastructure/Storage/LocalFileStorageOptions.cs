namespace FileStoringService.Infrastructure.Storage;

public sealed class LocalFileStorageOptions
{
    public string RootPath { get; set; } = "storage";
}