namespace Registration.Api.Contracts;

public sealed record AccessResponse(string Subject, string[] Permissions);
