using Feedback.Api.Application;
using Feedback.Api.Contracts;
using Feedback.Api.Infrastructure;
using Feedback.Api.Repositories;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.OpenApi;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddSingleton<IFeedbackRepository, DevelopmentFeedbackRepository>();
builder.Services.AddSingleton<FeedbackSummaryService>();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options => options.SwaggerDoc("v1", new OpenApiInfo
{
    Title = "Feedback summary — development demo",
    Version = "v1",
    Description = "Fictional, nonpersistent sample data only. No live database integration."
}));

var app = builder.Build();

if (!app.Environment.IsDevelopment() ||
    !bool.TryParse(app.Configuration["Feedback:UseSampleData"], out var useSampleData) ||
    !useSampleData)
{
    throw new InvalidOperationException(
        "Unsupported Feedback configuration. This demo requires the Development environment " +
        "and Feedback:UseSampleData=true. Database mode is not implemented; sample data is never a fallback.");
}

app.Logger.LogWarning("Development demo: using fictional, nonpersistent feedback samples. No database is connected.");
app.UseSwagger();
app.UseSwaggerUI(options => options.SwaggerEndpoint("/swagger/v1/swagger.json", "Feedback demo v1"));

app.MapGet("/events/{eventId}/feedback-summary",
    async Task<Results<Ok<FeedbackSummaryResponse>, BadRequest<ApiErrorResponse>>>
    (string eventId, FeedbackSummaryService service, CancellationToken cancellationToken) =>
    {
        // Parse here instead of a :guid route constraint so malformed IDs return our 400 body.
        if (!Guid.TryParse(eventId, out var id) || id == Guid.Empty)
        {
            return TypedResults.BadRequest(new ApiErrorResponse(400, "Invalid event ID", "invalid_event_id"));
        }

        return TypedResults.Ok(await service.GetSummaryAsync(id, cancellationToken));
    })
    .WithName("GetFeedbackSummary")
    .WithSummary("Summarize fictional development feedback for one event")
    .WithDescription("Returns all five rating counts and the unrounded mean. Unknown UUIDs return an empty summary. No writes or external service calls.");

app.Run();

public partial class Program;
