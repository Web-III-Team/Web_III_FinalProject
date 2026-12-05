using Microsoft.AspNetCore.Mvc;
using Profile.Api.Application;
using Profile.Api.Contracts;
using Profile.Api.Security;
using Profile.Domain.Services;

namespace Profile.Api.Endpoints;

/// <summary>Profile routes. Every route requires the caller to own the profile in the URL.</summary>
public static class ProfileEndpoints
{
    /// <summary>Largest request accepted at the HTTP layer: the 2 MB image plus multipart overhead.</summary>
    public const long MaxRequestBytes = ProfileImageRules.MaxBytes + 64 * 1024;

    private static readonly ApiErrorResponse MissingFile =
        new(400, "Send the picture as multipart/form-data with one part named \"file\".", "missing_file");

    private static readonly ApiErrorResponse TooLarge =
        new(413, $"Image is larger than {ProfileImageRules.MaxBytes / (1024 * 1024)} MB.", "file_too_large");

    /// <summary>Maps the profile routes.</summary>
    public static IEndpointRouteBuilder MapProfileEndpoints(this IEndpointRouteBuilder app)
    {
        var profiles = app.MapGroup("/profiles/{userId:guid}")
            .RequireAuthorization(ProfileSecurity.ProfileOwnerPolicy)
            .WithTags("Profiles");

        profiles.MapGet("", async (Guid userId, ProfileService service, CancellationToken ct) =>
            {
                var result = await service.GetAsync(userId, ct);
                return result.Error is { } error ? Error(error) : Results.Ok(result.Value);
            })
            .WithName("GetProfile")
            .WithSummary("Get your profile.")
            .Produces<ProfileResponse>()
            .Produces<ApiErrorResponse>(404)
            .Produces<ApiErrorResponse>(503);

        profiles.MapPut("/picture", async (Guid userId, HttpRequest request, ProfileService service, CancellationToken ct) =>
            {
                if (!request.HasFormContentType) return Results.BadRequest(MissingFile);

                IFormCollection form;
                try { form = await request.ReadFormAsync(ct); }
                catch (BadHttpRequestException e) when (e.StatusCode == StatusCodes.Status413PayloadTooLarge)
                { return Results.Json(TooLarge, statusCode: 413); }
                catch (Exception e) when (e is InvalidDataException or IOException or BadHttpRequestException)
                { return Results.BadRequest(MissingFile); }

                var file = form.Files.GetFile("file");
                if (file is null) return Results.BadRequest(MissingFile);
                if (file.Length > ProfileImageRules.MaxBytes) return Results.Json(TooLarge, statusCode: 413);

                var content = new byte[file.Length];
                await using (var stream = file.OpenReadStream())
                    await stream.ReadExactlyAsync(content, ct);

                var result = await service.SetPictureAsync(userId, file.ContentType, content, ct);
                return result.Error is { } error ? Error(error) : Results.Ok(result.Value);
            })
            .WithMetadata(new RequestSizeLimitAttribute(MaxRequestBytes))
            .RequireRateLimiting(UploadRateLimiting.PolicyName)
            .WithName("SetProfilePicture")
            .WithSummary("Upload or replace your profile picture (JPEG or PNG, up to 2 MB).")
            .WithDescription("multipart/form-data with one part named \"file\". The part's Content-Type, the file's bytes, and its header must agree.")
            .Produces<ProfileResponse>()
            .Produces<ApiErrorResponse>(400)
            .Produces<ApiErrorResponse>(413)
            .Produces<ApiErrorResponse>(429)
            .Produces<ApiErrorResponse>(503);

        profiles.MapGet("/picture", async (Guid userId, HttpContext http, ProfileService service, CancellationToken ct) =>
            {
                var result = await service.GetPictureAsync(userId, ct);
                if (result.Error is { } error) return Error(error);

                http.Response.Headers.CacheControl = "private, no-store";
                http.Response.Headers.XContentTypeOptions = "nosniff";
                return Results.File(result.Value!.Content, result.Value.ContentType);
            })
            .WithName("GetProfilePicture")
            .WithSummary("Download your current profile picture.")
            .Produces(200, contentType: "image/png")
            .Produces<ApiErrorResponse>(404)
            .Produces<ApiErrorResponse>(503);

        return app;
    }

    private static IResult Error(ProfileError error) => Results.Json(error.ToResponse(), statusCode: error.Status);
}
