namespace Attendance.Api.Contracts;

public sealed record OpenSessionRequest(Guid EventId);
public sealed record SessionResponse(Guid EventId, string Status, DateTimeOffset OpenedAt, DateTimeOffset? ClosedAt);
public sealed record ApiErrorResponse(int Status, string Title, string Code);
