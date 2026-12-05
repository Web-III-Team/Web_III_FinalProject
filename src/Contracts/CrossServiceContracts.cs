namespace ClubEvents.Contracts.Clubs
{
    /// <summary>
    /// Fields of <c>GET /clubs/{clubId}/organizers/{organizerId}/eligibility</c> that Events reads before it creates a
    /// draft. All values are nullable so the consumer can reject a response with a missing field.
    /// </summary>
    /// <param name="ClubId">The club that was checked; must equal the requested ID.</param>
    /// <param name="OrganizerId">The organizer that was checked; must equal the requested ID.</param>
    /// <param name="IsActive">Whether the club is active.</param>
    /// <param name="IsOrganizer">Whether the person is assigned as an organizer of the club.</param>
    public sealed record OrganizerEligibilityContract(Guid? ClubId, Guid? OrganizerId, bool? IsActive, bool? IsOrganizer);
}

namespace ClubEvents.Contracts.Events
{
    /// <summary>Fields of <c>GET /events/{eventId}</c> that Registration and Attendance read to check an event's state.</summary>
    /// <param name="Id">The event ID; must equal the requested ID.</param>
    /// <param name="Status">The event's lifecycle status, e.g. <c>Draft</c>, <c>Published</c>, or <c>Cancelled</c>.</param>
    public sealed record EventStatusContract(Guid Id, string Status);
}

namespace ClubEvents.Contracts.Registration
{
    /// <summary>Fields of <c>GET /registrations/{registrationId}</c> that Attendance reads before a check-in.</summary>
    /// <param name="Id">The registration ID; must equal the requested ID.</param>
    /// <param name="EventId">The event the registration belongs to.</param>
    /// <param name="StudentId">The registered student.</param>
    /// <param name="Status">The registration status, e.g. <c>Registered</c> or <c>Cancelled</c>.</param>
    public sealed record RegistrationLookupContract(Guid Id, Guid EventId, Guid StudentId, string Status);
}

namespace ClubEvents.Contracts.Attendance
{
    /// <summary>
    /// Fields of <c>GET /attendance/{attendanceId}</c> that Feedback reads before it accepts feedback. All values are
    /// nullable so the consumer can reject a response with a missing field.
    /// </summary>
    /// <param name="Id">The attendance record ID; must equal the requested ID.</param>
    /// <param name="EventId">The event that was attended; must equal the event being rated.</param>
    /// <param name="RegistrationId">The registration that was checked in.</param>
    /// <param name="StudentId">The student who attended; must equal the caller.</param>
    /// <param name="CheckedInAt">When the student checked in.</param>
    public sealed record AttendanceRecordContract(
        Guid? Id, Guid? EventId, Guid? RegistrationId, Guid? StudentId, DateTimeOffset? CheckedInAt);
}
