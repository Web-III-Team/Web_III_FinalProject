using Registration.Api.Contracts;
using Registration.Domain.Entities;
using Registration.Domain.Services;

namespace Registration.Api.Services;

public sealed class EventRegistrationService(IEventRegistrationRepository repository, TimeProvider clock)
{
    public async Task<(EventRegistrationResponse? Value, ApiErrorResponse? Error)> RegisterAsync(
        Guid eventId, Guid studentId, CancellationToken ct)
    {
        if (eventId == Guid.Empty) return (null, new(400, "Event ID is required.", "invalid_event_id"));
        var result = await repository.TryRegisterAsync(eventId, studentId, clock.GetUtcNow(), ct);
        return result.Result switch
        {
            RegistrationWriteResult.Created => (Map(result.Registration!), null),
            RegistrationWriteResult.SettingsMissing => (null, new(404, "Registration is not configured.", "registration_settings_not_found")),
            RegistrationWriteResult.NotOpen => (null, new(409, "Registration is closed.", "registration_closed")),
            RegistrationWriteResult.Full => (null, new(409, "This event is full.", "event_full")),
            RegistrationWriteResult.Duplicate => (null, new(409, "You are already registered.", "duplicate_registration")),
            _ => throw new InvalidOperationException("Unknown registration result.")
        };
    }
    public async Task<EventRegistrationResponse?> GetAsync(Guid id, CancellationToken ct)
    {
        var result = await repository.GetAsync(id, ct);
        return result is null ? null : Map(result);
    }
    public async Task<(EventRegistrationResponse? Value, ApiErrorResponse? Error)> CancelAsync(
        Guid id, Guid studentId, CancellationToken ct)
    {
        var result = await repository.CancelAsync(id, studentId, clock.GetUtcNow(), ct);
        return result.Found ? (Map(result.Registration!), null)
            : (null, new(404, "Registration not found.", "registration_not_found"));
    }
    private static EventRegistrationResponse Map(EventRegistration x) =>
        new(x.Id, x.EventId, x.StudentId, x.Status, x.CreatedAt, x.CancelledAt);
}

