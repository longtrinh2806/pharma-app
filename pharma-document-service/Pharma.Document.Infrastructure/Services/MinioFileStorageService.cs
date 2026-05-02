using Pharma.Document.Application.Services;

namespace Pharma.Document.Infrastructure.Services;

public class MinioFileStorageService : IFileStorageService
{
    public Task<string> UploadAsync(string fileName, Stream content, CancellationToken cancellationToken = default)
    {
        throw new NotImplementedException();
    }

    public Task<Stream> DownloadAsync(string storageKey, CancellationToken cancellationToken = default)
    {
        throw new NotImplementedException();
    }

    public Task DeleteAsync(string storageKey, CancellationToken cancellationToken = default)
    {
        throw new NotImplementedException();
    }
}
