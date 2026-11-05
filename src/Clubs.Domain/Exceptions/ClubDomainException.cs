namespace Clubs.Domain.Exceptions;

/// <summary>Describes invalid Club Registry domain input.</summary>
public sealed class ClubDomainException(string message) : Exception(message);
