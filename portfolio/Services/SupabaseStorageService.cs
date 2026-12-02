using System.Net.Http.Headers;

namespace portfolio.Services;

/// <summary>Uploads and deletes public project images in the configured Supabase Storage bucket.</summary>
public sealed class SupabaseStorageService
{
    private readonly HttpClient _http;
    private readonly string _url;
    private readonly string _key;
    private readonly string _bucket;

    public SupabaseStorageService(HttpClient http, IConfiguration configuration)
    {
        _http = http;
        _url = (configuration["Supabase:Url"] ?? "").TrimEnd('/');
        _key = configuration["Supabase:SecretKey"] ?? "";
        _bucket = configuration["Supabase:Bucket"] ?? "";

        if (!Uri.TryCreate(_url, UriKind.Absolute, out var uri) ||
            (uri.Scheme != Uri.UriSchemeHttps && !uri.IsLoopback))
            throw new InvalidOperationException("Supabase:Url must be a valid HTTPS project URL.");
        if (string.IsNullOrWhiteSpace(_key))
            throw new InvalidOperationException("Supabase:SecretKey is missing from User Secrets.");
        if (string.IsNullOrWhiteSpace(_bucket))
            throw new InvalidOperationException("Supabase:Bucket is missing from User Secrets.");
    }

    private string BucketSegment => Uri.EscapeDataString(_bucket);

    private string EncodePath(string path) =>
        string.Join("/", path.Split('/').Select(Uri.EscapeDataString));

    // New Supabase secret keys (sb_secret_...) are opaque API keys, not JWTs.
    // Send them only through apikey. Legacy service_role keys are JWTs and
    // continue to work in both headers.
    private void AddAuthenticationHeaders(HttpRequestMessage request)
    {
        request.Headers.Add("apikey", _key);
        if (!_key.StartsWith("sb_secret_", StringComparison.Ordinal))
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _key);
        }
    }

    public async Task<string> UploadAsync(long? projectId, IFormFile file, CancellationToken cancellationToken = default)
    {
        if (file == null || file.Length == 0) throw new ArgumentException("The image file is empty.", nameof(file));
        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
        var folder = projectId.HasValue && projectId.Value > 0 ? projectId.Value.ToString() : "new";
        var objectPath = $"projects/{folder}/{Guid.NewGuid():N}{extension}";
        var url = $"{_url}/storage/v1/object/{BucketSegment}/{EncodePath(objectPath)}";

        using var request = new HttpRequestMessage(HttpMethod.Post, url);
        AddAuthenticationHeaders(request);
        request.Headers.Add("x-upsert", "false");
        var content = new StreamContent(file.OpenReadStream());
        content.Headers.ContentType = new MediaTypeHeaderValue(
            string.IsNullOrWhiteSpace(file.ContentType) ? "application/octet-stream" : file.ContentType);
        request.Content = content;

        using var response = await _http.SendAsync(request, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            var detail = await response.Content.ReadAsStringAsync(cancellationToken);
            throw new HttpRequestException($"Supabase Storage upload failed ({(int)response.StatusCode}): {detail}");
        }

        return $"{_url}/storage/v1/object/public/{BucketSegment}/{EncodePath(objectPath)}";
    }

    public bool IsManagedPublicUrl(string? publicUrl)
    {
        if (!Uri.TryCreate(publicUrl, UriKind.Absolute, out var candidate) ||
            !Uri.TryCreate(_url, UriKind.Absolute, out var root)) return false;
        var prefix = $"{_url}/storage/v1/object/public/{BucketSegment}/";
        return candidate.Scheme == Uri.UriSchemeHttps &&
               candidate.Host.Equals(root.Host, StringComparison.OrdinalIgnoreCase) &&
               publicUrl!.StartsWith(prefix, StringComparison.OrdinalIgnoreCase);
    }

    public async Task DeleteAsync(string publicUrl, CancellationToken cancellationToken = default)
    {
        // Do not delete external image URLs or URLs from another bucket.
        if (!IsManagedPublicUrl(publicUrl)) return;

        var prefix = $"{_url}/storage/v1/object/public/{BucketSegment}/";
        var objectPath = publicUrl[prefix.Length..];
        if (string.IsNullOrWhiteSpace(objectPath)) return;

        var deleteUrl = $"{_url}/storage/v1/object/{BucketSegment}/{EncodePath(
            string.Join("/", objectPath.Split('/').Select(Uri.UnescapeDataString)))}";
        using var request = new HttpRequestMessage(HttpMethod.Delete, deleteUrl);
        AddAuthenticationHeaders(request);

        using var response = await _http.SendAsync(request, cancellationToken);
        if (response.StatusCode == System.Net.HttpStatusCode.NotFound) return;
        if (!response.IsSuccessStatusCode)
        {
            var detail = await response.Content.ReadAsStringAsync(cancellationToken);
            throw new HttpRequestException($"Supabase Storage delete failed ({(int)response.StatusCode}): {detail}");
        }
    }
}
