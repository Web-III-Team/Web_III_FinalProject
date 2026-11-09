using System.Security.Claims;
using Events.Api.Contracts;
using Events.Api.Integration;
using Events.Data.Repositories;
using Events.Domain.Entities;
using Events.Domain.Exceptions;

namespace Events.Api.Application;

/// <summary>Expected event application failures.</summary>
public enum EventFailure
{
    /// <summary>No failure.</summary>
    None,
    /// <summary>Invalid event ID.</summary>
    InvalidId,
    /// <summary>Invalid club reference.</summary>
    InvalidClubId,
    /// <summary>Invalid organizer reference.</summary>
    InvalidOrganizerId,
    /// <summary>The actor's validated subject is not a UUID.</summary>
    InvalidActor,
    /// <summary>Invalid event content or schedule.</summary>
    InvalidEvent,
    /// <summary>A positive expected revision is required.</summary>
    InvalidVersion,
    /// <summary>The event does not exist.</summary>
    NotFound,
    /// <summary>The current actor cannot perform this operation.</summary>
    Forbidden,
    /// <summary>The event is not editable.</summary>
    NotDraft,
    /// <summary>The draft revision changed.</summary>
    Conflict,
    /// <summary>The club does not exist.</summary>
    ClubNotFound,
    /// <summary>The club is inactive.</summary>
    ClubInactive,
    /// <summary>The organizer is not assigned to the club.</summary>
    NotOrganizer,
    /// <summary>Club Registry could not be verified.</summary>
    DependencyUnavailable,
    /// <summary>Event persistence is unavailable.</summary>
    StorageUnavailable
}

/// <summary>An application result independent of HTTP types.</summary>
public sealed record EventOperationResult(EventResponse? Event, EventFailure Failure);

/// <summary>Orchestrates domain rules, resource authorization and owning repository operations.</summary>
public sealed partial class EventService(Func<IEventRepository> repository, IClubEligibilityClient eligibility)
{
    /// <summary>Creates a draft only after verifying its organizer's club eligibility.</summary>
    public async Task<EventOperationResult> CreateAsync(CreateEventRequest request, ClaimsPrincipal actor,
        string bearerToken, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        if (!TryId(actor.FindFirst("sub")?.Value, out var actorId)) return Failure(EventFailure.InvalidActor);
        if (!TryId(request.ClubId, out var clubId)) return Failure(EventFailure.InvalidClubId);
        if (!TryId(request.OrganizerId, out var organizerId)) return Failure(EventFailure.InvalidOrganizerId);
        if (actorId != organizerId) return Failure(EventFailure.Forbidden);
        if (request.StartsAt is null || request.EndsAt is null) return Failure(EventFailure.InvalidEvent);
        PlannedEvent item;
        try { item = new(Guid.NewGuid(), clubId, organizerId, request.Title, request.Description, request.StartsAt.Value, request.EndsAt.Value); }
        catch (EventDomainException) { return Failure(EventFailure.InvalidEvent); }

        var check = await eligibility.CheckAsync(clubId, organizerId, bearerToken, ct);
        if (check != ClubEligibilityResult.Eligible)
            return Failure(check switch
            {
                ClubEligibilityResult.ClubNotFound => EventFailure.ClubNotFound,
                ClubEligibilityResult.Inactive => EventFailure.ClubInactive,
                ClubEligibilityResult.NotOrganizer => EventFailure.NotOrganizer,
                _ => EventFailure.DependencyUnavailable
            });
        try
        {
            await repository().AddAsync(item, ct);
            return Success(item);
        }
        catch (EventStorageUnavailableException) { return Failure(EventFailure.StorageUnavailable); }
    }

    /// <summary>Retrieves a locally persisted event with draft privacy checks.</summary>
    public async Task<EventOperationResult> GetAsync(string id, ClaimsPrincipal actor, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        if (!TryId(id, out var eventId)) return Failure(EventFailure.InvalidId);
        if (!TryId(actor.FindFirst("sub")?.Value, out var actorId)) return Failure(EventFailure.InvalidActor);
        try
        {
            var item = await repository().GetAsync(eventId, ct);
            if (item is null) return Failure(EventFailure.NotFound);
            if (item.Status != EventStatus.Published && item.OrganizerId != actorId && !actor.HasClaim("user_role", "staff"))
                return Failure(EventFailure.Forbidden);
            return Success(item);
        }
        catch (EventStorageUnavailableException) { return Failure(EventFailure.StorageUnavailable); }
    }

    /// <summary>Edits only the owner's draft using an atomic expected-version check.</summary>
    public async Task<EventOperationResult> UpdateAsync(string id, UpdateEventRequest request, ClaimsPrincipal actor, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        if (!TryId(id, out var eventId)) return Failure(EventFailure.InvalidId);
        if (!TryId(actor.FindFirst("sub")?.Value, out var actorId)) return Failure(EventFailure.InvalidActor);
        if (request.Version is null or <= 0 or long.MaxValue) return Failure(EventFailure.InvalidVersion);
        if (request.StartsAt is null || request.EndsAt is null) return Failure(EventFailure.InvalidEvent);
        // Validate editable fields before resolving storage, without modifying the actual aggregate.
        try { PlannedEvent.ValidateContent(request.Title, request.Description, request.StartsAt.Value, request.EndsAt.Value); }
        catch (EventDomainException) { return Failure(EventFailure.InvalidEvent); }
        try
        {
            var item = await repository().GetAsync(eventId, ct);
            if (item is null) return Failure(EventFailure.NotFound);
            if (item.OrganizerId != actorId) return Failure(EventFailure.Forbidden);
            if (item.Status != EventStatus.Draft) return Failure(EventFailure.NotDraft);
            if (item.Version != request.Version.Value) return Failure(EventFailure.Conflict);
            item.EditDraft(request.Title, request.Description, request.StartsAt.Value, request.EndsAt.Value);
            return await repository().TryUpdateDraftAsync(item, request.Version.Value, ct)
                ? Success(item) : Failure(EventFailure.Conflict);
        }
        catch (EventStorageUnavailableException) { return Failure(EventFailure.StorageUnavailable); }
    }

    private static bool TryId(string? value, out Guid id) => Guid.TryParse(value, out id) && id != Guid.Empty;
    private static EventOperationResult Failure(EventFailure failure) => new(null, failure);
    private static EventOperationResult Success(PlannedEvent item) => new(new EventResponse(item.Id, item.ClubId,
        item.OrganizerId, item.Title, item.Description, item.StartsAt, item.EndsAt,
        item.Status.ToString().ToLowerInvariant(), item.Version), EventFailure.None);
}
