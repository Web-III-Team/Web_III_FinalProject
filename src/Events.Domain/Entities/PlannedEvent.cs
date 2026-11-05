using System.Text;
using Events.Domain.Exceptions;

namespace Events.Domain.Entities;

/// <summary>An event aggregate with immutable ownership, UTC schedule and guarded draft edits.</summary>
public sealed class PlannedEvent
{
    /// <summary>Maximum title length in UTF-16 code units.</summary>
    public const int MaxTitleLength = 200;
    /// <summary>Maximum description length in UTF-16 code units.</summary>
    public const int MaxDescriptionLength = 2000;
    private PlannedEvent() { }

    /// <summary>Creates an editable draft. External references are validated identifiers, not foreign keys.</summary>
    public PlannedEvent(Guid id, Guid clubId, Guid organizerId, string? title, string? description,
        DateTimeOffset startsAt, DateTimeOffset endsAt)
    {
        if (id == Guid.Empty || clubId == Guid.Empty || organizerId == Guid.Empty)
            throw new EventDomainException("Event, club and organizer IDs must be nonzero.");
        var fields = Validate(title, description, startsAt, endsAt);
        Id = id; ClubId = clubId; OrganizerId = organizerId;
        Apply(fields);
        Status = EventStatus.Draft;
        Version = 1;
    }

    /// <summary>Event identity.</summary>
    public Guid Id { get; private set; }
    /// <summary>External Club Registry reference.</summary>
    public Guid ClubId { get; private set; }
    /// <summary>Immutable organizer identity.</summary>
    public Guid OrganizerId { get; private set; }
    /// <summary>Trimmed title.</summary>
    public string Title { get; private set; } = string.Empty;
    /// <summary>Optional trimmed description.</summary>
    public string? Description { get; private set; }
    /// <summary>UTC start, at PostgreSQL microsecond precision.</summary>
    public DateTimeOffset StartsAt { get; private set; }
    /// <summary>UTC end, strictly after start.</summary>
    public DateTimeOffset EndsAt { get; private set; }
    /// <summary>Current lifecycle state.</summary>
    public EventStatus Status { get; private set; }
    /// <summary>Monotonically increasing concurrency revision.</summary>
    public long Version { get; private set; }

    /// <summary>Validates draft content without constructing an aggregate or changing its identity.</summary>
    public static void ValidateContent(string? title, string? description, DateTimeOffset startsAt, DateTimeOffset endsAt)
        => _ = Validate(title, description, startsAt, endsAt);

    /// <summary>Changes draft content and advances its revision without changing ownership.</summary>
    public void EditDraft(string? title, string? description, DateTimeOffset startsAt, DateTimeOffset endsAt)
    {
        if (Status != EventStatus.Draft) throw new EventDomainException("Only drafts can be edited.");
        var fields = Validate(title, description, startsAt, endsAt);
        var nextVersion = checked(Version + 1);
        Apply(fields);
        Version = nextVersion;
    }

    /// <summary>Applies the pure draft-to-published transition; application eligibility must be checked first.</summary>
    public void Publish()
    {
        if (Status != EventStatus.Draft) throw new EventDomainException("Only drafts can be published.");
        var nextVersion = checked(Version + 1);
        Status = EventStatus.Published;
        Version = nextVersion;
    }

    /// <summary>Cancels a draft or published event once; repetition preserves its revision.</summary>
    public void Cancel()
    {
        if (Status == EventStatus.Cancelled) return;
        if (Status is not (EventStatus.Draft or EventStatus.Published))
            throw new EventDomainException("This event cannot be cancelled.");
        var nextVersion = checked(Version + 1);
        Status = EventStatus.Cancelled;
        Version = nextVersion;
    }

    private static (string Title, string? Description, DateTimeOffset Start, DateTimeOffset End) Validate(
        string? title, string? description, DateTimeOffset start, DateTimeOffset end)
    {
        var trimmedTitle = title?.Trim();
        var trimmedDescription = string.IsNullOrWhiteSpace(description) ? null : description.Trim();
        if (string.IsNullOrWhiteSpace(trimmedTitle) || trimmedTitle.Length > MaxTitleLength || trimmedTitle.Any(char.IsControl))
            throw new EventDomainException("A title of 1 to 200 characters is required.");
        if (trimmedDescription?.Length > MaxDescriptionLength || trimmedDescription?.Contains('\0') == true)
            throw new EventDomainException("Description must not exceed 2000 characters or contain NUL.");
        try { _ = trimmedTitle.Normalize(); _ = trimmedDescription?.Normalize(); }
        catch (ArgumentException) { throw new EventDomainException("Text contains invalid Unicode."); }
        var utcStart = Microseconds(start);
        var utcEnd = Microseconds(end);
        if (utcStart == default || utcEnd <= utcStart)
            throw new EventDomainException("End must follow a nondefault start at microsecond precision.");
        return (trimmedTitle, trimmedDescription, utcStart, utcEnd);
    }

    private static DateTimeOffset Microseconds(DateTimeOffset value) =>
        new(value.UtcTicks - value.UtcTicks % 10, TimeSpan.Zero);

    private void Apply((string Title, string? Description, DateTimeOffset Start, DateTimeOffset End) fields)
    {
        Title = fields.Title; Description = fields.Description;
        StartsAt = fields.Start; EndsAt = fields.End;
    }
}
