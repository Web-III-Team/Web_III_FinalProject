using Registration.Data.Repositories;
using Registration.Domain.Entities;
using Registration.Domain.Services;

namespace Registration.IntegrationTests;

public sealed class EventRegistrationRepositoryTests
{
    private static readonly DateTimeOffset Now = new(2026, 11, 5, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task ConcurrentSignupsCannotExceedCapacity()
    {
        var settings = new InMemoryRegistrationSettingsRepository();
        var eventId = Guid.NewGuid();
        await settings.TryAddAsync(new RegistrationSettings(eventId, 1, Now.AddHours(-1), Now.AddHours(1)), default);
        var registrations = new InMemoryEventRegistrationRepository(settings);
        var calls = Enumerable.Range(0, 20).Select(_ =>
            registrations.TryRegisterAsync(eventId, Guid.NewGuid(), Now, default));
        var outcomes = await Task.WhenAll(calls);
        Assert.Single(outcomes, x => x.Result == RegistrationWriteResult.Created);
        Assert.Equal(19, outcomes.Count(x => x.Result == RegistrationWriteResult.Full));
    }
    [Fact]
    public async Task DuplicateActiveSignupIsRejectedAndCancellationReleasesPlace()
    {
        var settings = new InMemoryRegistrationSettingsRepository();
        var eventId = Guid.NewGuid();
        var studentId = Guid.NewGuid();
        await settings.TryAddAsync(new RegistrationSettings(eventId, 1, Now.AddHours(-1), Now.AddHours(1)), default);
        var registrations = new InMemoryEventRegistrationRepository(settings);
        var first = await registrations.TryRegisterAsync(eventId, studentId, Now, default);
        Assert.Equal(RegistrationWriteResult.Created, first.Result);
        Assert.Equal(RegistrationWriteResult.Duplicate,
            (await registrations.TryRegisterAsync(eventId, studentId, Now, default)).Result);
        Assert.Equal(0, (await settings.GetAsync(eventId, default))!.RemainingCapacity);
        Assert.False((await registrations.CancelAsync(first.Registration!.Id, Guid.NewGuid(), Now, default)).Found);
        var cancelled = await registrations.CancelAsync(first.Registration.Id, studentId, Now, default);
        Assert.True(cancelled.Changed);
        Assert.False((await registrations.CancelAsync(first.Registration.Id, studentId, Now, default)).Changed);
        Assert.Equal(1, (await settings.GetAsync(eventId, default))!.RemainingCapacity);
        Assert.Equal(RegistrationWriteResult.Created,
            (await registrations.TryRegisterAsync(eventId, studentId, Now, default)).Result);
    }
    [Fact]
    public async Task OutsideWindowDoesNotWrite()
    {
        var settings = new InMemoryRegistrationSettingsRepository();
        var eventId = Guid.NewGuid();
        await settings.TryAddAsync(new RegistrationSettings(eventId, 2, Now.AddHours(1), Now.AddHours(2)), default);
        var registrations = new InMemoryEventRegistrationRepository(settings);
        Assert.Equal(RegistrationWriteResult.NotOpen,
            (await registrations.TryRegisterAsync(eventId, Guid.NewGuid(), Now, default)).Result);
        Assert.Equal(2, (await settings.GetAsync(eventId, default))!.RemainingCapacity);
    }
}

