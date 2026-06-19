using Amazon.S3;
using Amazon.S3.Model;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Selora.Infrastructure.Configuration;

namespace Selora.Infrastructure.Services;

/// <summary>
/// Uploads generated static sites to Cloudflare R2 (S3-compatible).
/// Requires R2Storage.Enabled and credentials in configuration.
/// </summary>
public class R2StaticSiteStorage
{
    private readonly R2StorageSettings _settings;
    private readonly ILogger<R2StaticSiteStorage> _logger;

    public R2StaticSiteStorage(IOptions<R2StorageSettings> settings, ILogger<R2StaticSiteStorage> logger)
    {
        _settings = settings.Value;
        _logger = logger;
    }

    public bool IsEnabled => _settings.Enabled
        && !string.IsNullOrWhiteSpace(_settings.AccountId)
        && !string.IsNullOrWhiteSpace(_settings.BucketName);

    public async Task UploadDirectoryAsync(string localDirectory, string remotePrefix, CancellationToken cancellationToken = default)
    {
        if (!IsEnabled)
        {
            throw new InvalidOperationException("R2 storage is not configured.");
        }

        var config = new AmazonS3Config
        {
            ServiceURL = $"https://{_settings.AccountId}.r2.cloudflarestorage.com",
            ForcePathStyle = true
        };

        using var client = new AmazonS3Client(_settings.AccessKeyId, _settings.SecretAccessKey, config);

        foreach (var file in Directory.GetFiles(localDirectory, "*", SearchOption.AllDirectories))
        {
            var relative = Path.GetRelativePath(localDirectory, file).Replace('\\', '/');
            var key = $"{remotePrefix.TrimEnd('/')}/{relative}";
            var contentType = GetContentType(file);

            await using var stream = File.OpenRead(file);
            await client.PutObjectAsync(new PutObjectRequest
            {
                BucketName = _settings.BucketName,
                Key = key,
                InputStream = stream,
                ContentType = contentType,
                DisablePayloadSigning = true
            }, cancellationToken);

            _logger.LogInformation("Uploaded {Key} to R2", key);
        }
    }

    private static string GetContentType(string path) => Path.GetExtension(path).ToLowerInvariant() switch
    {
        ".html" => "text/html; charset=utf-8",
        ".css" => "text/css",
        ".js" => "application/javascript",
        ".xml" => "application/xml",
        ".webp" => "image/webp",
        ".jpg" or ".jpeg" => "image/jpeg",
        ".png" => "image/png",
        ".svg" => "image/svg+xml",
        _ => "application/octet-stream"
    };

    public async Task CopyPrefixAsync(string sourcePrefix, string destinationPrefix, CancellationToken cancellationToken = default)
    {
        if (!IsEnabled)
        {
            throw new InvalidOperationException("R2 storage is not configured.");
        }

        var config = new AmazonS3Config
        {
            ServiceURL = $"https://{_settings.AccountId}.r2.cloudflarestorage.com",
            ForcePathStyle = true
        };

        using var client = new AmazonS3Client(_settings.AccessKeyId, _settings.SecretAccessKey, config);
        var normalizedSource = sourcePrefix.TrimEnd('/') + "/";
        var normalizedDest = destinationPrefix.TrimEnd('/') + "/";

        string? continuationToken = null;
        do
        {
            var listResponse = await client.ListObjectsV2Async(new ListObjectsV2Request
            {
                BucketName = _settings.BucketName,
                Prefix = normalizedSource,
                ContinuationToken = continuationToken
            }, cancellationToken);

            foreach (var obj in listResponse.S3Objects)
            {
                if (obj.Key.EndsWith('/'))
                {
                    continue;
                }

                var relativeKey = obj.Key[normalizedSource.Length..];
                var destKey = normalizedDest + relativeKey;

                using var getResponse = await client.GetObjectAsync(_settings.BucketName, obj.Key, cancellationToken);
                await client.PutObjectAsync(new PutObjectRequest
                {
                    BucketName = _settings.BucketName,
                    Key = destKey,
                    InputStream = getResponse.ResponseStream,
                    ContentType = GetContentType(destKey),
                    DisablePayloadSigning = true
                }, cancellationToken);

                _logger.LogInformation("Copied R2 object {Source} to {Dest}", obj.Key, destKey);
            }

            continuationToken = listResponse.IsTruncated ? listResponse.NextContinuationToken : null;
        } while (continuationToken is not null);
    }
}
