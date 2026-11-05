using System.Net.Http.Headers;
using System.Security.Claims;
using Events.Api.Application;
using Events.Api.Contracts;

namespace Events.Api.Endpoints;

public static partial class EventEndpoints
{
    private static void MapEventLifecycleEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPost("/events/{id}/publish", async (string id, EventTransitionRequest request,
            ClaimsPrincipal actor, HttpContext context, EventService service, CancellationToken ct) =>
            {
                var token = AuthenticationHeaderValue.TryParse(context.Request.Headers.Authorization, out var header)
                    && string.Equals(header.Scheme, "Bearer", StringComparison.OrdinalIgnoreCase)
                    ? header.Parameter ?? "" : "";
                var result = await service.PublishAsync(id, request, actor, token, ct);
                return result.Event is { } item && result.Failure == EventFailure.None
                    ? Results.Ok(item) : MapFailure(result.Failure);
            })
            .RequireAuthorization("EventsWrite").WithName("PublishEvent")
            .WithSummary("Publishes the owner's draft after rechecking club eligibility and its expected version.")
            .Produces<EventResponse>().Produces<ApiErrorResponse>(400).Produces<ApiErrorResponse>(403)
            .Produces<ApiErrorResponse>(404).Produces<ApiErrorResponse>(409).Produces<ApiErrorResponse>(503);

        endpoints.MapPost("/events/{id}/cancel", async (string id, EventTransitionRequest request,
            ClaimsPrincipal actor, EventService service, CancellationToken ct) =>
            {
                var result = await service.CancelAsync(id, request, actor, ct);
                return result.Event is { } item && result.Failure == EventFailure.None
                    ? Results.Ok(item) : MapFailure(result.Failure);
            })
            .RequireAuthorization("EventsWrite").WithName("CancelEvent")
            .WithSummary("Cancels the owner's event locally; repeating cancellation preserves its revision.")
            .Produces<EventResponse>().Produces<ApiErrorResponse>(400).Produces<ApiErrorResponse>(403)
            .Produces<ApiErrorResponse>(404).Produces<ApiErrorResponse>(409).Produces<ApiErrorResponse>(503);
    }
}
