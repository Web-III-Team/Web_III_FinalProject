namespace Events.Domain.Entities;

/// <summary>Lifecycle states of a planned event.</summary>
public enum EventStatus
{
    /// <summary>An editable, unpublished event.</summary>
    Draft,
    /// <summary>An event available for registration configuration.</summary>
    Published,
    /// <summary>An event cancelled by its organizer.</summary>
    Cancelled
}
