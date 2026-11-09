using System.Collections.Concurrent;
using Registration.Domain.Entities;
using Registration.Domain.Services;

namespace Registration.Data.Repositories;

public sealed class InMemoryRegistrationSettingsRepository : IRegistrationSettingsRepository
{
    private readonly ConcurrentDictionary<Guid, RegistrationSettings> settings = new();
    public Task<RegistrationSettings?> GetAsync(Guid eventId, CancellationToken ct) =>
        Task.FromResult(settings.GetValueOrDefault(eventId));
    public Task<bool> TryAddAsync(RegistrationSettings value, CancellationToken ct) =>
        Task.FromResult(settings.TryAdd(value.EventId, value));
}

