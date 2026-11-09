namespace Feedback.Api.Contracts;

public sealed record ApiErrorResponse(int Status, string Title, string Code);
