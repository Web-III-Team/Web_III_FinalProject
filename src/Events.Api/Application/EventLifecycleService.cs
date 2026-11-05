using System.Security.Claims;
using Events.Api.Contracts;
using Events.Api.Integration;
using Events.Data.Repositories;
using Events.Domain.Entities;

namespace Events.Api.Application;

public sealed partial class EventService
{
    /// <summary>Publishes the owner's draft after rechecking its saved club and organizer eligibility.</summary>
    public async Task<EventOperationResult> PublishAsync(string id, EventTransitionRequest request,
        ClaimsPrincipal actor, string bearerToken, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        if (!TryId(id, out var eventId)) return Failure(EventFailure.InvalidId);
        if (!TryId(actor.FindFirst("sub")?.Value, out var actorId)) return Failure(EventFailure.InvalidActor);
        if (request.Version is null or <= 0 or long.MaxValue) return Failure(EventFailure.InvalidVersion);

        try
        {
            var store = repository();
            var item = await store.GetAsync(eventId, ct);
            if (item is null) return Failure(EventFailure.NotFound);
            if (item.OrganizerId != actorId) return Failure(EventFailure.Forbidden);
            if (item.Status != EventStatus.Draft) return Failure(EventFailure.NotDraft);
            if (item.Version != request.Version.Value) return Failure(EventFailure.Conflict);

            var check = await eligibility.CheckAsync(item.ClubId, item.OrganizerId, bearerToken, ct);
            if (check != ClubEligibilityResult.Eligible)
                return Failure(check switch
                {
                    ClubEligibilityResult.ClubNotFound => EventFailure.ClubNotFound,
                    ClubEligibilityResult.Inactive => EventFailure.ClubInactive,
                    ClubEligibilityResult.NotOrganizer => EventFailure.NotOrganizer,
                    _ => EventFailure.DependencyUnavailable
                });
            ct.ThrowIfCancellationRequested();
            item.Publish();
            return await store.TryTransitionAsync(item, EventStatus.Draft, request.Version.Value, ct)
                ? Success(item) : Failure(EventFailure.Conflict);
        }
        catch (EventStorageUnavailableException) { return Failure(EventFailure.StorageUnavailable); }
    }

    /// <summary>Cancels an owner's event locally; repeated or concurrent cancellation is harmless.</summary>
    public async Task<EventOperationResult> CancelAsync(string id, EventTransitionRequest request,
        ClaimsPrincipal actor, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        if (!TryId(id, out var eventId)) return Failure(EventFailure.InvalidId);
        if (!TryId(actor.FindFirst("sub")?.Value, out var actorId)) return Failure(EventFailure.InvalidActor);
        if (request.Version is null or <= 0 or long.MaxValue) return Failure(EventFailure.InvalidVersion);

        try
        {
            var store = repository();
            var item = await store.GetAsync(eventId, ct);
            if (item is null) return Failure(EventFailure.NotFound);
            if (item.OrganizerId != actorId) return Failure(EventFailure.Forbidden);
            if (item.Status == EventStatus.Cancelled) return Success(item);
            if (item.Version != request.Version.Value) return Failure(EventFailure.Conflict);

            var previousStatus = item.Status;
            item.Cancel();
            if (await store.TryTransitionAsync(item, previousStatus, request.Version.Value, ct)) return Success(item);

            // Another cancellation may have won the compare-and-swap. It is still the desired result.
            var current = await store.GetAsync(eventId, ct);
            if (current is null) return Failure(EventFailure.NotFound);
            return current.OrganizerId == actorId && current.Status == EventStatus.Cancelled
                ? Success(current) : Failure(EventFailure.Conflict);
        }
        catch (EventStorageUnavailableException) { return Failure(EventFailure.StorageUnavailable); }
    }
}
