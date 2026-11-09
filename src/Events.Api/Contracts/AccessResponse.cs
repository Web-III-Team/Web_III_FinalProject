namespace Events.Api.Contracts;

/// <summary>Reports a successful policy check without performing a business operation.</summary>
/// <param name="Service">The service that evaluated the policy.</param>
/// <param name="Subject">The actor's subject from the validated bearer token.</param>
/// <param name="Policy">The policy satisfied by this request.</param>
public sealed record AccessResponse(string Service, string Subject, string Policy);
