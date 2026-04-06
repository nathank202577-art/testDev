using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;

namespace PetFoodPricing.Server.Services;

/// <summary>
/// Abstraction over Azure Blob Storage operations used by the pricing API.
/// </summary>
public interface IBlobStorageService
{
    /// <summary>
    /// Uploads a stream to Azure Blob Storage and returns the public URL of the blob.
    /// </summary>
    /// <param name="containerName">Name of the target blob container.</param>
    /// <param name="blobName">Name (path) of the blob within the container.</param>
    /// <param name="content">Stream containing the blob data.</param>
    /// <param name="contentType">MIME content type (e.g. "image/png").</param>
    /// <returns>The absolute URL of the uploaded blob.</returns>
    Task<string> UploadAsync(string containerName, string blobName, Stream content, string contentType);

    /// <summary>
    /// Deletes a blob from Azure Blob Storage.  Does not throw if the blob does not exist.
    /// </summary>
    /// <param name="containerName">Name of the container that holds the blob.</param>
    /// <param name="blobName">Name (path) of the blob to delete.</param>
    Task DeleteAsync(string containerName, string blobName);
}

/// <summary>
/// Azure Blob Storage implementation of <see cref="IBlobStorageService"/>.
/// Registered as a scoped service in the DI container.
/// </summary>
public class BlobStorageService : IBlobStorageService
{
    private readonly BlobServiceClient _blobServiceClient;
    private readonly ILogger<BlobStorageService> _logger;

    /// <summary>
    /// Initializes a new instance of <see cref="BlobStorageService"/>.
    /// </summary>
    /// <param name="blobServiceClient">Azure SDK client injected via DI.</param>
    /// <param name="logger">Logger instance.</param>
    public BlobStorageService(BlobServiceClient blobServiceClient, ILogger<BlobStorageService> logger)
    {
        _blobServiceClient = blobServiceClient;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<string> UploadAsync(
        string containerName,
        string blobName,
        Stream content,
        string contentType)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(containerName);
        ArgumentException.ThrowIfNullOrWhiteSpace(blobName);
        ArgumentNullException.ThrowIfNull(content);

        BlobContainerClient containerClient =
            _blobServiceClient.GetBlobContainerClient(containerName);

        await containerClient.CreateIfNotExistsAsync(PublicAccessType.Blob);

        BlobClient blobClient = containerClient.GetBlobClient(blobName);

        _logger.LogInformation("Uploading blob {BlobName} to container {Container}.", blobName, containerName);

        await blobClient.UploadAsync(content, new BlobHttpHeaders { ContentType = contentType }, overwrite: true);

        string url = blobClient.Uri.ToString();

        _logger.LogInformation("Blob uploaded successfully: {Url}", url);

        return url;
    }

    /// <inheritdoc />
    public async Task DeleteAsync(string containerName, string blobName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(containerName);
        ArgumentException.ThrowIfNullOrWhiteSpace(blobName);

        BlobContainerClient containerClient =
            _blobServiceClient.GetBlobContainerClient(containerName);

        BlobClient blobClient = containerClient.GetBlobClient(blobName);

        _logger.LogInformation("Deleting blob {BlobName} from container {Container}.", blobName, containerName);

        bool deleted = await blobClient.DeleteIfExistsAsync();

        if (deleted)
            _logger.LogInformation("Blob {BlobName} deleted.", blobName);
        else
            _logger.LogWarning("Blob {BlobName} was not found; nothing deleted.", blobName);
    }
}
