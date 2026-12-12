using Amazon.S3;
using Amazon.S3.Model;
using Demo.Application.Common;

namespace Demo.Infrastructure.Storage;

public sealed class S3ObjectStorage : IObjectStorage
{
    private readonly IAmazonS3 _client;
    private readonly string _bucket;

    public S3ObjectStorage(IAmazonS3 client, string bucket)
    {
        _client = client;
        _bucket = bucket;
    }

    public async Task UploadAsync(
        string key,
        Stream content,
        string contentType,
        CancellationToken cancellationToken)
    {
        // Caller owns the stream and must authorize the object key.
        await _client.PutObjectAsync(new PutObjectRequest
        {
            BucketName = _bucket,
            Key = key,
            InputStream = content,
            ContentType = contentType,
            AutoCloseStream = false
        }, cancellationToken);
    }
}
