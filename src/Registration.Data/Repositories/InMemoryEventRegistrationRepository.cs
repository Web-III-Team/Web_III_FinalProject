using Registration.Domain.Entities;
using Registration.Domain.Services;

namespace Registration.Data.Repositories;

public sealed class InMemoryEventRegistrationRepository(IRegistrationSettingsRepository settings) : IEventRegistrationRepository
{
    private readonly object gate = new();
    private readonly Dictionary<Guid, EventRegistration> registrations = new();
    public Task<(RegistrationWriteResult Result, EventRegistration? Registration)> TryRegisterAsync(
        Guid eventId, Guid studentId, DateTimeOffset now, CancellationToken ct)
    {
        lock (gate)
        {
            var setting = settings.GetAsync(eventId, ct).GetAwaiter().GetResult();
            if (setting is null) return Task.FromResult((RegistrationWriteResult.SettingsMissing, (EventRegistration?)null));
            if (registrations.Values.Any(x => x.EventId == eventId && x.StudentId == studentId && x.CancelledAt is null))
                return Task.FromResult((RegistrationWriteResult.Duplicate, (EventRegistration?)null));
            if (!setting.IsOpen(now)) return Task.FromResult((RegistrationWriteResult.NotOpen, (EventRegistration?)null));
            if (!setting.TryReserve(now)) return Task.FromResult((RegistrationWriteResult.Full, (EventRegistration?)null));
            var registration = new EventRegistration(Guid.NewGuid(), eventId, studentId, now);
            registrations.Add(registration.Id, registration);
            return Task.FromResult((RegistrationWriteResult.Created, (EventRegistration?)registration));
        }
    }
    public Task<EventRegistration?> GetAsync(Guid id, CancellationToken ct)
    {
        lock (gate) return Task.FromResult(registrations.GetValueOrDefault(id));
    }
    public Task<(bool Found, bool Changed, EventRegistration? Registration)> CancelAsync(
        Guid id, Guid studentId, DateTimeOffset now, CancellationToken ct)
    {
        lock (gate)
        {
            if (!registrations.TryGetValue(id, out var registration) || registration.StudentId != studentId)
                return Task.FromResult((false, false, (EventRegistration?)null));
            var changed = registration.Cancel(now);
            if (changed) settings.GetAsync(registration.EventId, ct).GetAwaiter().GetResult()?.Release();
            return Task.FromResult((true, changed, (EventRegistration?)registration));
        }
    }
}

