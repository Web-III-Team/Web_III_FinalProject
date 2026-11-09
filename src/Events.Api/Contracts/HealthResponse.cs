namespace Events.Api.Contracts;

/// <summary>Host liveness response; does not report database or dependency readiness.</summary>
/// <param name="Service">The responding service.</param>
/// <param name="Status">The host liveness status.</param>
public sealed record HealthResponse(string Service, string Status);
