using Registration.Domain.Entities;

namespace Registration.Domain.Services;

public interface IRegistrationSettingsRepository
{
    Task<RegistrationSettings?> GetAsync(Guid eventId, CancellationToken ct);
    Task<bool> TryAddAsync(RegistrationSettings settings, CancellationToken ct);
}

