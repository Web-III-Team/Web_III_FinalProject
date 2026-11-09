using Registration.Domain.Entities;

namespace Registration.UnitTests;

public sealed class RegistrationSettingsTests
{
    private static readonly Guid EventId = Guid.NewGuid();
    private static readonly DateTimeOffset Open = new(2026, 11, 5, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public void RejectsInvalidConfiguration()
    {
        Assert.Throws<ArgumentException>(() => new RegistrationSettings(Guid.Empty, 10, Open, Open.AddHours(1)));
        Assert.Throws<ArgumentOutOfRangeException>(() => new RegistrationSettings(EventId, 0, Open, Open.AddHours(1)));
        Assert.Throws<ArgumentException>(() => new RegistrationSettings(EventId, 10, Open, Open));
        Assert.Throws<ArgumentException>(() => new RegistrationSettings(EventId, 10, Open.AddHours(1), Open));
    }
    [Fact]
    public void WindowIsInclusiveAtOpenExclusiveAtCloseAndCapacityIsBounded()
    {
        var settings = new RegistrationSettings(EventId, 1, Open, Open.AddHours(1));
        Assert.False(settings.TryReserve(Open.AddTicks(-1)));
        Assert.True(settings.TryReserve(Open));
        Assert.False(settings.TryReserve(Open.AddMinutes(1)));
        Assert.Equal(0, settings.RemainingCapacity);
        settings.Release();
        Assert.Equal(1, settings.RemainingCapacity);
        Assert.False(settings.TryReserve(Open.AddHours(1)));
    }
}

