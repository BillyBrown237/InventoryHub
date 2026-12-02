using System.Net.Http.Json;
using frontend.Models;

namespace frontend.Services;

public sealed class ProductApiService(HttpClient httpClient, IConfiguration configuration)
{
    private static readonly TimeSpan CacheDuration = TimeSpan.FromSeconds(30);
    private static readonly TimeSpan RequestTimeout = TimeSpan.FromSeconds(10);
    private readonly SemaphoreSlim cacheLock = new(1, 1);
    private IReadOnlyList<Product>? cachedProducts;
    private DateTimeOffset cacheExpiresAt;

    public async Task<IReadOnlyList<Product>> GetProductsAsync(CancellationToken cancellationToken = default)
    {
        await cacheLock.WaitAsync(cancellationToken);
        try
        {
            if (cachedProducts is not null && cacheExpiresAt > DateTimeOffset.UtcNow)
            {
                return cachedProducts;
            }

            var apiBaseUrl = configuration["BackendApiBaseUrl"];
            if (string.IsNullOrWhiteSpace(apiBaseUrl) ||
                !Uri.TryCreate(apiBaseUrl, UriKind.Absolute, out var apiBaseUri))
            {
                throw new InvalidOperationException("The product API URL is not configured correctly.");
            }

            using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeoutCts.CancelAfter(RequestTimeout);

            var productsUri = new Uri(apiBaseUri, "api/productlist");
            using var response = await httpClient.GetAsync(productsUri, timeoutCts.Token);
            if (!response.IsSuccessStatusCode)
            {
                throw new HttpRequestException(
                    $"The product API returned status code {(int)response.StatusCode}.",
                    null,
                    response.StatusCode);
            }

            var products = await response.Content.ReadFromJsonAsync<Product[]>(cancellationToken: timeoutCts.Token);
            if (products is null || products.Any(product =>
                product is null ||
                product.Id <= 0 ||
                string.IsNullOrWhiteSpace(product.Name) ||
                product.Price < 0 ||
                product.Stock < 0 ||
                product.Category is null ||
                product.Category.Id <= 0 ||
                string.IsNullOrWhiteSpace(product.Category.Name)))
            {
                throw new InvalidDataException("The product API returned an invalid response.");
            }

            cachedProducts = Array.AsReadOnly(products);
            cacheExpiresAt = DateTimeOffset.UtcNow.Add(CacheDuration);
            return cachedProducts;
        }
        finally
        {
            cacheLock.Release();
        }
    }
}
