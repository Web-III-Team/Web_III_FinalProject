using Clubs.Api.Application;
using Clubs.Api.Contracts;

namespace Clubs.Api.Endpoints;

public static partial class ClubEndpoints
{
    private static void MapClubManagementEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPost("/clubs/{id}/organizers", async (string id, AssignOrganizerRequest request, ClubService service, CancellationToken ct) =>
            {
                var result = await service.AssignOrganizerAsync(id, request.OrganizerId, ct);
                return result.Failure == ClubFailure.None && result.Assignment is { } assignment
                    ? Results.Ok(assignment) : MapFailure(result.Failure);
            })
            .RequireAuthorization("ClubsAdmin")
            .WithName("AssignClubOrganizer")
            .WithSummary("Assigns an organizer to a club, including an inactive club (staff only).")
            .Produces<OrganizerAssignmentResponse>().Produces<ApiErrorResponse>(400)
            .Produces<ApiErrorResponse>(404).Produces<ApiErrorResponse>(409).Produces<ApiErrorResponse>(503);

        endpoints.MapPatch("/clubs/{id}/status", async (string id, SetClubStatusRequest request, ClubService service, CancellationToken ct) =>
            {
                var result = await service.SetStatusAsync(id, request.IsActive, ct);
                return result.Failure == ClubFailure.None && result.Club is { } club
                    ? Results.Ok(club) : MapFailure(result.Failure);
            })
            .RequireAuthorization("ClubsAdmin")
            .WithName("SetClubStatus")
            .WithSummary("Sets active/inactive status; repeating the current status is harmless (staff only).")
            .Produces<ClubResponse>().Produces<ApiErrorResponse>(400)
            .Produces<ApiErrorResponse>(404).Produces<ApiErrorResponse>(503);

        endpoints.MapGet("/clubs/{id}/organizers/{organizerId}/eligibility", async (string id, string organizerId, ClubService service, CancellationToken ct) =>
            {
                var result = await service.GetEligibilityAsync(id, organizerId, ct);
                return result.Failure == ClubFailure.None && result.Eligibility is { } eligibility
                    ? Results.Ok(eligibility) : MapFailure(result.Failure);
            })
            .RequireAuthorization("ClubsRead")
            .WithName("GetClubOrganizerEligibility")
            .WithSummary("Reports club active status and organizer membership independently.")
            .Produces<ClubEligibilityResponse>().Produces<ApiErrorResponse>(400)
            .Produces<ApiErrorResponse>(404).Produces<ApiErrorResponse>(503);
    }
}
