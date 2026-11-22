extern alias AttendanceProvider;

using System.Net;
using Feedback.Api.Integration;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Hosting.Internal;
using Microsoft.Extensions.Logging.Abstractions;
using ProviderContracts = AttendanceProvider::Attendance.Api.Contracts;

namespace Feedback.ContractTests;

/// <summary>
/// Contract C5 (Feedback → Attendance, M4-07.5 / #71): request shape, provider response compatibility, and
/// fail-closed handling of every dependency failure.
/// </summary>
public sealed class AttendanceVerifierContractTests
{
    private static readonly Guid AttendanceId = Guid.Parse("a1a1a1a1-0000-4000-8000-000000000001");
    private static readonly Guid EventId = Guid.Parse("e1e1e1e1-0000-4000-8000-000000000001");
    private static readonly Guid StudentId = Guid.Parse("51515151-0000-4000-8000-000000000001");
    private const string Token = "caller-access-token";

    private readonly StubAttendance _attendance = new();

    private HttpAttendanceVerifier Verifier(string? baseUrl = "http://localhost:5105", string environment = "Testing",
        TimeSpan? timeout = null)
    {
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { [HttpAttendanceVerifier.BaseUrlKey] = baseUrl })
            .Build();
        var http = new HttpClient(_attendance) { Timeout = timeout ?? TimeSpan.FromSeconds(5) };
        return new HttpAttendanceVerifier(http, config, new HostingEnvironment { EnvironmentName = environment },
            NullLogger<HttpAttendanceVerifier>.Instance);
    }

    private static ProviderContracts.AttendanceResponse Record(Guid? id = null, Guid? eventId = null, Guid? studentId = null) =>
        new(id ?? AttendanceId, eventId ?? EventId, Guid.NewGuid(), studentId ?? StudentId, DateTimeOffset.UtcNow);

    private Task<AttendanceCheck> VerifyAsync(HttpAttendanceVerifier verifier, string token = Token) =>
        verifier.VerifyAsync(AttendanceId, EventId, StudentId, token, CancellationToken.None);

    // ── Request contract ─────────────────────────────────────────────────────

    [Fact]
    public async Task Request_CallsAttendanceRouteWithCallersBearerToken()
    {
        _attendance.ReturnsRecord(Record());

        await VerifyAsync(Verifier("http://localhost:5105/"));

        var request = Assert.Single(_attendance.Requests);
        Assert.Equal(HttpMethod.Get, request.Method);
        Assert.Equal($"http://localhost:5105/attendance/{AttendanceId:D}", request.RequestUri!.ToString());
        Assert.Equal("Bearer", request.Headers.Authorization!.Scheme);
        Assert.Equal(Token, request.Headers.Authorization.Parameter);
    }

    // ── Provider response compatibility ──────────────────────────────────────

    [Fact]
    public async Task ProviderRecord_MatchingEventAndStudent_IsVerified()
    {
        _attendance.ReturnsRecord(Record());
        Assert.Equal(AttendanceCheck.Verified, await VerifyAsync(Verifier()));
    }

    [Fact]
    public async Task ProviderRecord_DifferentEvent_IsMismatch()
    {
        _attendance.ReturnsRecord(Record(eventId: Guid.NewGuid()));
        Assert.Equal(AttendanceCheck.Mismatch, await VerifyAsync(Verifier()));
    }

    [Fact]
    public async Task ProviderRecord_DifferentStudent_IsMismatch()
    {
        _attendance.ReturnsRecord(Record(studentId: Guid.NewGuid()));
        Assert.Equal(AttendanceCheck.Mismatch, await VerifyAsync(Verifier()));
    }

    [Fact]
    public async Task ProviderRecord_DifferentAttendanceId_IsUnavailable()
    {
        _attendance.ReturnsRecord(Record(id: Guid.NewGuid()));
        Assert.Equal(AttendanceCheck.Unavailable, await VerifyAsync(Verifier()));
    }

    // ── Provider error responses ─────────────────────────────────────────────

    [Fact]
    public async Task Provider404_IsNotFound()
    {
        _attendance.ReturnsError(HttpStatusCode.NotFound, "attendance_not_found");
        Assert.Equal(AttendanceCheck.NotFound, await VerifyAsync(Verifier()));
    }

    [Theory]
    [InlineData(HttpStatusCode.Unauthorized)]
    [InlineData(HttpStatusCode.Forbidden)]
    public async Task Provider401Or403_IsForbidden(HttpStatusCode status)
    {
        _attendance.ReturnsError(status, "forbidden");
        Assert.Equal(AttendanceCheck.Forbidden, await VerifyAsync(Verifier()));
    }

    [Theory]
    [InlineData(HttpStatusCode.InternalServerError)]
    [InlineData(HttpStatusCode.BadGateway)]
    [InlineData(HttpStatusCode.ServiceUnavailable)]
    [InlineData(HttpStatusCode.BadRequest)]
    [InlineData(HttpStatusCode.Redirect)]
    public async Task ProviderOtherStatus_IsUnavailable(HttpStatusCode status)
    {
        _attendance.ReturnsError(status, "boom");
        Assert.Equal(AttendanceCheck.Unavailable, await VerifyAsync(Verifier()));
    }

    // ── Invalid provider data ────────────────────────────────────────────────

    [Theory]
    [InlineData("not json")]
    [InlineData("{}")]
    [InlineData("null")]
    [InlineData("[]")]
    [InlineData("""{"id":"a1a1a1a1-0000-4000-8000-000000000001","eventId":"e1e1e1e1-0000-4000-8000-000000000001"}""")]
    [InlineData("""{"id":"a1a1a1a1-0000-4000-8000-000000000001","eventId":"nope","studentId":"51515151-0000-4000-8000-000000000001"}""")]
    public async Task ProviderInvalidBody_IsUnavailable(string body)
    {
        _attendance.ReturnsRaw(body);
        Assert.Equal(AttendanceCheck.Unavailable, await VerifyAsync(Verifier()));
    }

    // ── Dependency down, slow, or unconfigured ───────────────────────────────

    [Fact]
    public async Task ProviderDown_IsUnavailable()
    {
        _attendance.IsDown();
        Assert.Equal(AttendanceCheck.Unavailable, await VerifyAsync(Verifier()));
    }

    [Fact]
    public async Task ProviderTimesOut_IsUnavailable()
    {
        _attendance.Hangs();
        Assert.Equal(AttendanceCheck.Unavailable, await VerifyAsync(Verifier(timeout: TimeSpan.FromMilliseconds(200))));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("not a url")]
    [InlineData("ftp://localhost/")]
    [InlineData("https://user:pass@attendance.example/")]
    [InlineData("https://attendance.example/?x=1")]
    public async Task MissingOrInvalidBaseUrl_IsUnavailableWithoutCalling(string? baseUrl)
    {
        Assert.Equal(AttendanceCheck.Unavailable, await VerifyAsync(Verifier(baseUrl)));
        Assert.Empty(_attendance.Requests);
    }

    [Fact]
    public async Task PlainHttpOutsideDevelopment_IsUnavailableWithoutCalling()
    {
        Assert.Equal(AttendanceCheck.Unavailable, await VerifyAsync(Verifier("http://attendance.internal/", environment: "Production")));
        Assert.Empty(_attendance.Requests);
    }

    [Fact]
    public async Task PlainHttpToNonLoopbackHost_IsUnavailableEvenInTesting()
    {
        Assert.Equal(AttendanceCheck.Unavailable, await VerifyAsync(Verifier("http://attendance.internal/")));
    }

    [Fact]
    public async Task HttpsOutsideDevelopment_IsAllowed()
    {
        _attendance.ReturnsRecord(Record());
        Assert.Equal(AttendanceCheck.Verified, await VerifyAsync(Verifier("https://attendance.example/", environment: "Production")));
    }

    [Fact]
    public async Task MissingCallerToken_IsForbiddenWithoutCalling()
    {
        Assert.Equal(AttendanceCheck.Forbidden, await VerifyAsync(Verifier(), token: " "));
        Assert.Empty(_attendance.Requests);
    }
}
