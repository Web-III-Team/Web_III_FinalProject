using System.Net;
using System.Net.Http.Json;
using Registration.Api.Contracts;
using Registration.Domain.Entities;
using Registration.Domain.Services;

namespace Registration.Api.Services;

public sealed class RegistrationSettingsService(
    IRegistrationSettingsRepository repository,
    IHttpClientFactory clients,
    IConfiguration config)
{
    public async Task<(RegistrationSettingsResponse? Value, ApiErrorResponse? Error)> ConfigureAsync(
        ConfigureRegistrationRequest request, CancellationToken ct)
    {
        RegistrationSettings settings;
        try { settings = new(request.EventId, request.Capacity, request.OpensAt, request.ClosesAt); }
        catch (ArgumentException e) { return (null, new(400, e.Message, "invalid_registration_settings")); }

        var baseUrl = config["EventPlanning:BaseUrl"];
        if (!Uri.TryCreate(baseUrl, UriKind.Absolute, out var uri) ||
            (uri.Scheme != Uri.UriSchemeHttps &&
             !(uri.Scheme == Uri.UriSchemeHttp && uri.Host == "localhost")))
            return (null, new(503, "Event Planning is not configured.", "dependency_unavailable"));
        try
        {
            using var client = clients.CreateClient("EventPlanning");
            client.BaseAddress = uri;
            using var response = await client.GetAsync($"/events/{request.EventId}", ct);
            if (response.StatusCode == HttpStatusCode.NotFound)
                return (null, new(400, "Event does not exist.", "event_not_found"));
            if (!response.IsSuccessStatusCode)
                return (null, new(503, "Event Planning is unavailable.", "dependency_unavailable"));
            var eventInfo = await response.Content.ReadFromJsonAsync<EventStatus>(cancellationToken: ct);
            if (eventInfo?.Id != request.EventId || !string.Equals(eventInfo.Status, "published", StringComparison.OrdinalIgnoreCase))
                return (null, new(400, "Event must be published.", "event_not_published"));
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested) { throw; }
        catch (Exception e) when (e is HttpRequestException or TaskCanceledException or System.Text.Json.JsonException)
        { return (null, new(503, "Event Planning is unavailable.", "dependency_unavailable")); }
        if (!await repository.TryAddAsync(settings, ct))
            return (null, new(409, "Registration is already configured.", "registration_config_exists"));
        return (Map(settings), null);
    }

    public async Task<RegistrationSettingsResponse?> GetAsync(Guid eventId, CancellationToken ct)
    {
        var settings = await repository.GetAsync(eventId, ct);
        return settings is null ? null : Map(settings);
    }
    private static RegistrationSettingsResponse Map(RegistrationSettings x) =>
        new(x.EventId, x.Capacity, x.OpensAt, x.ClosesAt, x.RemainingCapacity);
    private sealed record EventStatus(Guid Id, string Status);
}

