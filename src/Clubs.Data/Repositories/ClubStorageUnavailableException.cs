namespace Clubs.Data.Repositories;

/// <summary>Indicates a transient persistence failure without changing its original cause.</summary>
public sealed class ClubStorageUnavailableException(string message, Exception? innerException = null)
    : Exception(message, innerException);
