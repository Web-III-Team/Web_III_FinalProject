using System.Net.Http.Headers;
using System.Security.Claims;
using Events.Api.Application;
using Events.Api.Contracts;

namespace Events.Api.Endpoints;

/// <summary>Maps protected Event Planning draft and lifecycle operations.</summary>
public static partial class EventEndpoints
{
    /// <summary>Maps creation, local reads, owner-only draft edits and lifecycle actions.</summary>
    public static IEndpointRouteBuilder MapEventEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPost("/events", async (CreateEventRequest request, ClaimsPrincipal actor,
            HttpContext context, EventService service, CancellationToken ct) =>
            {
                var token = AuthenticationHeaderValue.TryParse(context.Request.Headers.Authorization, out var header)
                    && string.Equals(header.Scheme, "Bearer", StringComparison.OrdinalIgnoreCase) ? header.Parameter ?? "" : "";
                var result = await service.CreateAsync(request, actor, token, ct);
                return result.Event is { } item && result.Failure == EventFailure.None
                    ? Results.Created($"/events/{item.Id}", item) : MapFailure(result.Failure);
            })
            .RequireAuthorization("EventsWrite").WithName("CreateEventDraft")
            .WithSummary("Creates an organizer-owned draft after Club Registry eligibility verification.")
            .Produces<EventResponse>(201).Produces<ApiErrorResponse>(400).Produces<ApiErrorResponse>(403)
            .Produces<ApiErrorResponse>(404).Produces<ApiErrorResponse>(409).Produces<ApiErrorResponse>(503);

        endpoints.MapGet("/events/{id}", async (string id, ClaimsPrincipal actor, EventService service, CancellationToken ct) =>
            {
                var result = await service.GetAsync(id, actor, ct);
                return result.Event is { } item && result.Failure == EventFailure.None
                    ? Results.Ok(item) : MapFailure(result.Failure);
            })
            .RequireAuthorization("EventsRead").WithName("GetEvent")
            .WithSummary("Retrieves an event; drafts are visible only to their owner or staff.")
            .Produces<EventResponse>().Produces<ApiErrorResponse>(400).Produces<ApiErrorResponse>(403)
            .Produces<ApiErrorResponse>(404).Produces<ApiErrorResponse>(503);

        endpoints.MapPut("/events/{id}", async (string id, UpdateEventRequest request,
            ClaimsPrincipal actor, EventService service, CancellationToken ct) =>
            {
                var result = await service.UpdateAsync(id, request, actor, ct);
                return result.Event is { } item && result.Failure == EventFailure.None
                    ? Results.Ok(item) : MapFailure(result.Failure);
            })
            .RequireAuthorization("EventsWrite").WithName("EditEventDraft")
            .WithSummary("Edits the owner's draft using its expected version; club and organizer remain fixed.")
            .Produces<EventResponse>().Produces<ApiErrorResponse>(400).Produces<ApiErrorResponse>(403)
            .Produces<ApiErrorResponse>(404).Produces<ApiErrorResponse>(409).Produces<ApiErrorResponse>(503);
        endpoints.MapEventLifecycleEndpoints();
        return endpoints;
    }

    private static IResult MapFailure(EventFailure failure)
    {
        var error = failure switch
        {
            EventFailure.InvalidId => new ApiErrorResponse(400, "Invalid event ID", "invalid_event_id"),
            EventFailure.InvalidClubId => new(400, "Invalid club ID", "invalid_club_id"),
            EventFailure.InvalidOrganizerId => new(400, "Invalid organizer ID", "invalid_organizer_id"),
            EventFailure.InvalidActor => new(403, "Invalid actor identity", "invalid_actor_identity"),
            EventFailure.InvalidEvent => new(400, "Invalid event", "invalid_event"),
            EventFailure.InvalidVersion => new(400, "Invalid event version", "invalid_event_version"),
            EventFailure.NotFound => new(404, "Event not found", "event_not_found"),
            EventFailure.Forbidden => new(403, "Event access denied", "event_forbidden"),
            EventFailure.NotDraft => new(409, "Event must be a draft", "event_not_draft"),
            EventFailure.Conflict => new(409, "Event revision changed", "event_conflict"),
            EventFailure.ClubNotFound => new(404, "Club not found", "club_not_found"),
            EventFailure.ClubInactive => new(409, "Club is inactive", "club_inactive"),
            EventFailure.NotOrganizer => new(409, "Organizer is not assigned to club", "organizer_not_assigned"),
            EventFailure.DependencyUnavailable => new(503, "Club Registry is unavailable", "dependency_unavailable"),
            EventFailure.StorageUnavailable => new(503, "Event storage is unavailable", "storage_unavailable"),
            _ => throw new InvalidOperationException("Unexpected event result.")
        };
        return Results.Json(error, statusCode: error.Status);
    }
}
