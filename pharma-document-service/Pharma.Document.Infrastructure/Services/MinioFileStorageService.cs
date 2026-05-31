using Amazon.S3;
using Amazon.S3.Model;
using Amazon.S3.Util;
using Pharma.Document.Application.Services;
using Pharma.Document.Infrastructure.Configurations;

namespace Pharma.Document.Infrastructure.Services;

public class MinioFileStorageService(IAmazonS3 s3Client, MinioConfig config) : IFileStorageService
{
    private bool _bucketEnsured;

    public async Task<string> UploadAsync(string fileName, Stream content, CancellationToken cancellationToken)
    {
        await EnsureBucketExistsAsync(cancellationToken);

        await s3Client.PutObjectAsync(new PutObjectRequest
        {
            BucketName = config.DocumentsBucket,
            Key = fileName,
            InputStream = content,
            AutoCloseStream = false,
        }, cancellationToken);

        return fileName;
    }

    public Task<Stream> DownloadAsync(string storageKey, CancellationToken cancellationToken = default)
    {
        throw new NotImplementedException();
    }

    public Task DeleteAsync(string storageKey, CancellationToken cancellationToken = default)
    {
        throw new NotImplementedException();
    }

    #region Private Methods

    private async Task EnsureBucketExistsAsync(CancellationToken cancellationToken)
    {
        if (_bucketEnsured) return;

        var exists = await AmazonS3Util.DoesS3BucketExistV2Async(s3Client, config.DocumentsBucket);

        if (!exists)
        {
            await s3Client.PutBucketAsync(new PutBucketRequest
            {
                BucketName = config.DocumentsBucket,
                UseClientRegion = true,
            }, cancellationToken);
        }

        _bucketEnsured = true;
    }

    #endregion
}