namespace Shop.Application.Catalog;

public interface IFileStorage
{
    /// <summary>Stores the content under a generated name and returns its relative path, for example <c>products/abc.jpg</c>.</summary>
    Task<string> SaveAsync(string folder, string extension, Stream content, CancellationToken cancellationToken);

    Task DeleteAsync(string relativePath, CancellationToken cancellationToken);
}
