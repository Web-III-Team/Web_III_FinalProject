using Clubs.Api.Application;
using Clubs.Api.Contracts;

namespace Clubs.Api.Endpoints;

/// <summary>Maps the protected Club Registry HTTP boundary.</summary>
public static partial class ClubEndpoints
{
    /// <summary>Maps creation and retrieval without direct persistence access.</summary>
    public static IEndpointRouteBuilder MapClubEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPost("/clubs", async (CreateClubRequest request, ClubService service, CancellationToken ct) =>
            {
                var result = await service.CreateAsync(request.Name, ct);
                return result.Failure == ClubFailure.None && result.Club is { } club
                    ? Results.Created($"/clubs/{club.Id}", club)
                    : MapFailure(result.Failure);
            })
            .RequireAuthorization("ClubsAdmin")
            .WithName("CreateClub")
            .WithSummary("Creates an active club with a unique normalized name (staff only).")
            .Produces<ClubResponse>(StatusCodes.Status201Created)
            .Produces<ApiErrorResponse>(400).Produces<ApiErrorResponse>(409).Produces<ApiErrorResponse>(503);

        endpoints.MapGet("/clubs/{id}", async (string id, ClubService service, CancellationToken ct) =>
            {
                var result = await service.GetAsync(id, ct);
                return result.Failure == ClubFailure.None && result.Club is { } club
                    ? Results.Ok(club)
                    : MapFailure(result.Failure);
            })
            .RequireAuthorization("ClubsRead")
            .WithName("GetClub")
            .WithSummary("Retrieves a club by UUID.")
            .Produces<ClubResponse>().Produces<ApiErrorResponse>(400)
            .Produces<ApiErrorResponse>(404).Produces<ApiErrorResponse>(503);
        endpoints.MapClubManagementEndpoints();
        return endpoints;
    }

    private static IResult MapFailure(ClubFailure failure)
    {
        var error = failure switch
        {
            ClubFailure.InvalidName => new ApiErrorResponse(400, "Invalid club name", "invalid_club_name"),
            ClubFailure.InvalidId => new ApiErrorResponse(400, "Invalid club ID", "invalid_club_id"),
            ClubFailure.InvalidOrganizerId => new ApiErrorResponse(400, "Invalid organizer ID", "invalid_organizer_id"),
            ClubFailure.InvalidStatus => new ApiErrorResponse(400, "Club status is required", "invalid_club_status"),
            ClubFailure.DuplicateOrganizer => new ApiErrorResponse(409, "Organizer already assigned", "duplicate_organizer"),
            ClubFailure.DuplicateName => new ApiErrorResponse(409, "Club name already exists", "duplicate_club_name"),
            ClubFailure.NotFound => new ApiErrorResponse(404, "Club not found", "club_not_found"),
            ClubFailure.StorageUnavailable => new ApiErrorResponse(503, "Club storage is unavailable", "storage_unavailable"),
            _ => throw new InvalidOperationException("Unexpected club operation result.")
        };
        return Results.Json(error, statusCode: error.Status);
    }
}
