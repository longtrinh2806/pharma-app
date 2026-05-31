namespace Pharma.Document.Application.Services;

public interface IFileStorageService
{
    Task<string> UploadAsync(string fileName, Stream content, CancellationToken cancellationToken);
    Task<Stream> DownloadAsync(string storageKey, CancellationToken cancellationToken);
    Task DeleteAsync(string storageKey, CancellationToken cancellationToken);
}
