namespace Events.Data.Repositories;

/// <summary>An expected Event Planning persistence availability failure.</summary>
public sealed class EventStorageUnavailableException(string message, Exception? innerException = null)
    : Exception(message, innerException);
