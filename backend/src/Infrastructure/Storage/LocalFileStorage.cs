using Microsoft.Extensions.Options;
using Shop.Application.Catalog;

namespace Shop.Infrastructure.Storage;

public class LocalFileStorage(IOptions<FileStorageOptions> options) : IFileStorage
{
    private string Root => Path.GetFullPath(options.Value.RootPath);

    public async Task<string> SaveAsync(string folder, string extension, Stream content, CancellationToken cancellationToken)
    {
        var relativePath = $"{folder}/{Guid.NewGuid():N}{extension}";
        var fullPath = Resolve(relativePath);

        Directory.CreateDirectory(Path.GetDirectoryName(fullPath)!);
        await using var file = new FileStream(fullPath, FileMode.CreateNew, FileAccess.Write);
        await content.CopyToAsync(file, cancellationToken);
        return relativePath;
    }

    public Task DeleteAsync(string relativePath, CancellationToken cancellationToken)
    {
        File.Delete(Resolve(relativePath));
        return Task.CompletedTask;
    }

    private string Resolve(string relativePath)
    {
        var root = Root;
        var fullPath = Path.GetFullPath(Path.Combine(root, relativePath));
        if (!fullPath.StartsWith(root + Path.DirectorySeparatorChar, StringComparison.Ordinal))
        {
            throw new ArgumentException("Path is outside the storage root.", nameof(relativePath));
        }

        return fullPath;
    }
}
