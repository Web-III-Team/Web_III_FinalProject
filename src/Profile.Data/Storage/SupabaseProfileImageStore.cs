using System.Net;
using System.Net.Http.Headers;

namespace Profile.Data.Storage;

/// <summary>Settings for <see cref="SupabaseProfileImageStore"/>. Bound from the <c>Supabase</c> configuration section.</summary>
public sealed class SupabaseStorageOptions
{
    /// <summary>Project URL, e.g. <c>https://&lt;ref&gt;.supabase.co</c>.</summary>
    public string Url { get; set; } = "";

    /// <summary>Service-role key. SECRET: user-secrets locally, environment variable when deployed.</summary>
    public string ServiceRoleKey { get; set; } = "";

    /// <summary>Private bucket name.</summary>
    public string BucketName { get; set; } = "profile-pictures";

    /// <summary>Whether every value needed to call Storage is present and the URL is absolute HTTPS.</summary>
    public bool IsConfigured =>
        Uri.TryCreate(Url, UriKind.Absolute, out var uri) && uri.Scheme == Uri.UriSchemeHttps &&
        !string.IsNullOrWhiteSpace(ServiceRoleKey) && !string.IsNullOrWhiteSpace(BucketName);
}

/// <summary>
/// Supabase Storage adapter using the Storage REST API with the service-role key. Fails closed: missing
/// configuration, network errors, timeouts, and unexpected responses all raise
/// <see cref="ProfileStorageUnavailableException"/> with a message that leaks no URLs, keys, or bucket names.
/// </summary>
public sealed class SupabaseProfileImageStore(HttpClient http, SupabaseStorageOptions options) : IProfileImageStore
{
    /// <inheritdoc />
    public async Task UploadAsync(string objectKey, ReadOnlyMemory<byte> content, string contentType, CancellationToken ct)
    {
        using var request = CreateRequest(HttpMethod.Post, $"storage/v1/object/{Path(objectKey)}");
        request.Headers.Add("x-upsert", "false");
        request.Content = new ReadOnlyMemoryContent(content);
        request.Content.Headers.ContentType = new MediaTypeHeaderValue(contentType);
        using var response = await SendAsync(request, ct);
        if (!response.IsSuccessStatusCode) throw Unavailable("rejected the upload");
    }

    /// <inheritdoc />
    public async Task<byte[]?> ReadAsync(string objectKey, CancellationToken ct)
    {
        using var request = CreateRequest(HttpMethod.Get, $"storage/v1/object/authenticated/{Path(objectKey)}");
        using var response = await SendAsync(request, ct);
        if (response.IsSuccessStatusCode) return await response.Content.ReadAsByteArrayAsync(ct);
        if (await IsNotFoundAsync(response, ct)) return null;
        throw Unavailable("rejected the read");
    }

    /// <inheritdoc />
    public async Task DeleteAsync(string objectKey, CancellationToken ct)
    {
        using var request = CreateRequest(HttpMethod.Delete, $"storage/v1/object/{Path(objectKey)}");
        using var response = await SendAsync(request, ct);
        if (response.IsSuccessStatusCode || await IsNotFoundAsync(response, ct)) return;
        throw Unavailable("rejected the delete");
    }

    private HttpRequestMessage CreateRequest(HttpMethod method, string relative)
    {
        if (!options.IsConfigured) throw Unavailable("is not configured");
        var request = new HttpRequestMessage(method, new Uri(new Uri(options.Url.TrimEnd('/') + "/"), relative));
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", options.ServiceRoleKey);
        request.Headers.Add("apikey", options.ServiceRoleKey);
        return request;
    }

    private async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
    {
        try { return await http.SendAsync(request, ct); }
        catch (HttpRequestException e) { throw Unavailable("could not be reached", e); }
        catch (TaskCanceledException e) when (!ct.IsCancellationRequested) { throw Unavailable("timed out", e); }
    }

    // Supabase Storage reports a missing object as 404, or as 400 with a not_found body on some versions.
    private static async Task<bool> IsNotFoundAsync(HttpResponseMessage response, CancellationToken ct)
    {
        if (response.StatusCode == HttpStatusCode.NotFound) return true;
        if (response.StatusCode != HttpStatusCode.BadRequest) return false;
        var body = await response.Content.ReadAsStringAsync(ct);
        return body.Contains("not_found", StringComparison.OrdinalIgnoreCase) ||
               body.Contains("Object not found", StringComparison.OrdinalIgnoreCase);
    }

    private string Path(string objectKey) =>
        Uri.EscapeDataString(options.BucketName) + "/" +
        string.Join('/', objectKey.Split('/').Select(Uri.EscapeDataString));

    private static ProfileStorageUnavailableException Unavailable(string what, Exception? inner = null) =>
        new($"Profile image storage {what}.", inner);
}
