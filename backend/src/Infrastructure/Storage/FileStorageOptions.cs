namespace Shop.Infrastructure.Storage;

public class FileStorageOptions
{
    public const string SectionName = "Storage";
    public const string RequestPath = "/uploads";

    /// <summary>Folder for uploaded files. The API resolves a relative value against its content root.</summary>
    public string RootPath { get; set; } = "uploads";
}
