using Registration.Domain.Entities;

namespace Registration.Domain.Services;

public enum RegistrationWriteResult { Created, SettingsMissing, NotOpen, Full, Duplicate }
public interface IEventRegistrationRepository
{
    Task<(RegistrationWriteResult Result, EventRegistration? Registration)> TryRegisterAsync(
        Guid eventId, Guid studentId, DateTimeOffset now, CancellationToken ct);
    Task<EventRegistration?> GetAsync(Guid id, CancellationToken ct);
    Task<(bool Found, bool Changed, EventRegistration? Registration)> CancelAsync(
        Guid id, Guid studentId, DateTimeOffset now, CancellationToken ct);
}

