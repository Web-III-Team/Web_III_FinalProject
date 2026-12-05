extern alias ClubsProvider;
extern alias EventsProvider;
extern alias RegistrationProvider;
extern alias AttendanceProvider;

using System.Reflection;
using System.Text.Json;
using ClubEvents.Contracts.Attendance;
using ClubEvents.Contracts.Clubs;
using ClubEvents.Contracts.Events;
using ClubEvents.Contracts.Registration;
using ClubsApi = ClubsProvider::Clubs.Api.Contracts;
using EventsApi = EventsProvider::Events.Api.Contracts;
using RegistrationApi = RegistrationProvider::Registration.Api.Contracts;
using AttendanceApi = AttendanceProvider::Attendance.Api.Contracts;

namespace Contracts.Tests;

/// <summary>
/// Each provider's real response type, serialized the way its Minimal API does (web JSON defaults), must still
/// deserialize into the shared contract the consumer reads, with every field carried across.
/// </summary>
public sealed class ProviderCompatibilityTests
{
    private static readonly JsonSerializerOptions Web = new(JsonSerializerDefaults.Web);

    private static TContract RoundTrip<TContract>(object providerResponse) =>
        JsonSerializer.Deserialize<TContract>(JsonSerializer.Serialize(providerResponse, providerResponse.GetType(), Web), Web)!;

    [Fact]
    public void ClubsEligibility_SatisfiesOrganizerEligibilityContract()
    {
        var provider = new ClubsApi.ClubEligibilityResponse(Guid.NewGuid(), Guid.NewGuid(), true, false);

        var contract = RoundTrip<OrganizerEligibilityContract>(provider);

        Assert.Equal(provider.ClubId, contract.ClubId);
        Assert.Equal(provider.OrganizerId, contract.OrganizerId);
        Assert.Equal(provider.IsActive, contract.IsActive);
        Assert.Equal(provider.IsOrganizer, contract.IsOrganizer);
    }

    [Fact]
    public void EventsGetEvent_SatisfiesEventStatusContract()
    {
        var provider = new EventsApi.EventResponse(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "Welcome night",
            null, DateTimeOffset.UtcNow.AddDays(7), DateTimeOffset.UtcNow.AddDays(7).AddHours(2), "Published", 3);

        var contract = RoundTrip<EventStatusContract>(provider);

        Assert.Equal(provider.Id, contract.Id);
        Assert.Equal("Published", contract.Status);
    }

    [Fact]
    public void RegistrationGetRegistration_SatisfiesRegistrationLookupContract()
    {
        var provider = new RegistrationApi.EventRegistrationResponse(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(),
            "Registered", DateTimeOffset.UtcNow, null);

        var contract = RoundTrip<RegistrationLookupContract>(provider);

        Assert.Equal(provider.Id, contract.Id);
        Assert.Equal(provider.EventId, contract.EventId);
        Assert.Equal(provider.StudentId, contract.StudentId);
        Assert.Equal(provider.Status, contract.Status);
    }

    [Fact]
    public void AttendanceGetAttendance_SatisfiesAttendanceRecordContract()
    {
        var provider = new AttendanceApi.AttendanceResponse(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(),
            DateTimeOffset.UtcNow);

        var contract = RoundTrip<AttendanceRecordContract>(provider);

        Assert.Equal(provider.Id, contract.Id);
        Assert.Equal(provider.EventId, contract.EventId);
        Assert.Equal(provider.RegistrationId, contract.RegistrationId);
        Assert.Equal(provider.StudentId, contract.StudentId);
        Assert.Equal(provider.CheckedInAt, contract.CheckedInAt);
    }

    public static TheoryData<Type, Type> Pairs => new()
    {
        { typeof(OrganizerEligibilityContract), typeof(ClubsApi.ClubEligibilityResponse) },
        { typeof(EventStatusContract), typeof(EventsApi.EventResponse) },
        { typeof(RegistrationLookupContract), typeof(RegistrationApi.EventRegistrationResponse) },
        { typeof(AttendanceRecordContract), typeof(AttendanceApi.AttendanceResponse) },
    };

    /// <summary>Every field a consumer reads exists on the provider with a compatible type (ignoring nullability).</summary>
    [Theory, MemberData(nameof(Pairs))]
    public void EveryContractField_ExistsOnProviderWithCompatibleType(Type contract, Type provider)
    {
        foreach (var field in contract.GetProperties(BindingFlags.Public | BindingFlags.Instance))
        {
            var match = provider.GetProperty(field.Name, BindingFlags.Public | BindingFlags.Instance);
            Assert.True(match is not null, $"{provider.Name} no longer has {field.Name}, which {contract.Name} needs.");
            var expected = Nullable.GetUnderlyingType(field.PropertyType) ?? field.PropertyType;
            var actual = Nullable.GetUnderlyingType(match!.PropertyType) ?? match.PropertyType;
            Assert.True(expected == actual, $"{provider.Name}.{field.Name} is {actual.Name}; {contract.Name} expects {expected.Name}.");
        }
    }

    [Fact]
    public void MissingField_DeserializesAsNull_SoConsumersCanFailClosed()
    {
        var contract = JsonSerializer.Deserialize<AttendanceRecordContract>("""{"id":"a1a1a1a1-0000-4000-8000-000000000001"}""", Web)!;

        Assert.NotNull(contract.Id);
        Assert.Null(contract.EventId);
        Assert.Null(contract.StudentId);
    }
}
