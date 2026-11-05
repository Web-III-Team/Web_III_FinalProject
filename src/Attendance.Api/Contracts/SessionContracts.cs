namespace Attendance.Api.Contracts;

public sealed record OpenSessionRequest(Guid EventId);
public sealed record SessionResponse(Guid EventId, string Status, DateTimeOffset OpenedAt, DateTimeOffset? ClosedAt);
public sealed record ApiErrorResponse(int Status, string Title, string Code);
public sealed record CheckInRequest(Guid RegistrationId);
public sealed record AttendanceResponse(Guid Id, Guid EventId, Guid RegistrationId, Guid StudentId, DateTimeOffset CheckedInAt);
