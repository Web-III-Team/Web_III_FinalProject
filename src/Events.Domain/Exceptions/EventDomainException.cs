namespace Events.Domain.Exceptions;

/// <summary>A violation of event input or state invariants.</summary>
public sealed class EventDomainException(string message) : Exception(message);
