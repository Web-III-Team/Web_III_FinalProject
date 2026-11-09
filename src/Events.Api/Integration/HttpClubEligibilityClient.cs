using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;

namespace Events.Api.Integration;

/// <summary>A fail-closed HTTP adapter for Club Registry; never substitutes successful eligibility.</summary>
public sealed class HttpClubEligibilityClient(HttpClient httpClient, IConfiguration configuration,
    IHostEnvironment environment) : IClubEligibilityClient
{
    /// <inheritdoc />
    public async Task<ClubEligibilityResult> CheckAsync(Guid clubId, Guid organizerId, string bearerToken, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        if (!TryBaseUrl(out var baseUrl) || string.IsNullOrWhiteSpace(bearerToken))
            return ClubEligibilityResult.Unavailable;

        using var request = new HttpRequestMessage(HttpMethod.Get,
            new Uri(baseUrl, $"clubs/{clubId}/organizers/{organizerId}/eligibility"));
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", bearerToken);
        try
        {
            using var response = await httpClient.SendAsync(request, ct);
            if (response.StatusCode == HttpStatusCode.NotFound) return ClubEligibilityResult.ClubNotFound;
            if (response.StatusCode != HttpStatusCode.OK) return ClubEligibilityResult.Unavailable;
            var body = await response.Content.ReadFromJsonAsync<EligibilityPayload>(cancellationToken: ct);
            if (body is null || body.ClubId != clubId || body.OrganizerId != organizerId ||
                body.IsActive is null || body.IsOrganizer is null)
                return ClubEligibilityResult.Unavailable;
            if (!body.IsActive.Value) return ClubEligibilityResult.Inactive;
            return body.IsOrganizer.Value ? ClubEligibilityResult.Eligible : ClubEligibilityResult.NotOrganizer;
        }
        catch (HttpRequestException) { return ClubEligibilityResult.Unavailable; }
        catch (JsonException) { return ClubEligibilityResult.Unavailable; }
        catch (NotSupportedException) { return ClubEligibilityResult.Unavailable; }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested)
        { return ClubEligibilityResult.Unavailable; }
    }

    private bool TryBaseUrl(out Uri baseUrl)
    {
        baseUrl = null!;
        var value = configuration["Services:Clubs:BaseUrl"]?.Trim();
        if (!Uri.TryCreate(value, UriKind.Absolute, out var candidate) ||
            !string.IsNullOrEmpty(candidate.UserInfo) || !string.IsNullOrEmpty(candidate.Query) ||
            !string.IsNullOrEmpty(candidate.Fragment)) return false;
        var permittedHttp = (environment.IsDevelopment() || environment.IsEnvironment("Testing")) &&
            candidate.Scheme == Uri.UriSchemeHttp && candidate.IsLoopback;
        if (candidate.Scheme != Uri.UriSchemeHttps && !permittedHttp) return false;
        baseUrl = new Uri(candidate.AbsoluteUri.TrimEnd('/') + "/");
        return true;
    }

    private sealed record EligibilityPayload(Guid? ClubId, Guid? OrganizerId, bool? IsActive, bool? IsOrganizer);
}
