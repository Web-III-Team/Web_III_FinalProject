extern alias AttendanceProvider;

using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Security.Cryptography;
using Feedback.Api.Contracts;
using Feedback.Api.Integration;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using ProviderContracts = AttendanceProvider::Attendance.Api.Contracts;

namespace Feedback.ContractTests;

/// <summary>Runs the real Feedback API with the Attendance dependency replaced by <see cref="StubAttendance"/>.</summary>
public sealed class FeedbackWithStubAttendanceFactory : WebApplicationFactory<Program>
{
    public const string Issuer = "https://test-issuer.invalid/auth/v1";
    public static readonly RsaSecurityKey Key = new(RSA.Create(2048));

    public StubAttendance Attendance { get; } = new();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("Feedback:UseInMemory", "true");
        builder.UseSetting(HttpAttendanceVerifier.BaseUrlKey, "http://localhost:5105");
        builder.ConfigureTestServices(services =>
        {
            services.AddHttpClient<IAttendanceVerifier, HttpAttendanceVerifier>()
                .ConfigurePrimaryHttpMessageHandler(() => Attendance);
            services.PostConfigure<JwtBearerOptions>("Bearer", options =>
            {
                options.Authority = null;
                options.RequireHttpsMetadata = false;
                options.Events = new JwtBearerEvents();
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidIssuer = Issuer, ValidAudience = "authenticated", IssuerSigningKey = Key,
                    ValidateIssuer = true, ValidateAudience = true, ValidateLifetime = true, ValidateIssuerSigningKey = true,
                    NameClaimType = "sub", RoleClaimType = "user_role",
                };
            });
        });
    }

    public static string Token(Guid student, string role = "student") => new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
    {
        Issuer = Issuer, Audience = "authenticated", Expires = DateTime.UtcNow.AddHours(1),
        Subject = new ClaimsIdentity([new Claim("sub", student.ToString()), new Claim("user_role", role)]),
        SigningCredentials = new SigningCredentials(Key, SecurityAlgorithms.RsaSha256),
    });
}

/// <summary>Contract C5 at the API boundary: POST /feedback maps each Attendance outcome to the documented response.</summary>
public sealed class FeedbackSubmitWithAttendanceTests(FeedbackWithStubAttendanceFactory factory)
    : IClassFixture<FeedbackWithStubAttendanceFactory>
{
    private readonly Guid _student = Guid.NewGuid();
    private readonly Guid _event = Guid.NewGuid();
    private readonly Guid _attendance = Guid.NewGuid();

    private async Task<HttpResponseMessage> SubmitAsync(string? token = null)
    {
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer",
            token ?? FeedbackWithStubAttendanceFactory.Token(_student));
        return await client.PostAsJsonAsync("/feedback", new SubmitFeedbackRequest(_event, _attendance, 4, "Great talk"));
    }

    private void AttendanceReturnsOwnRecord() =>
        factory.Attendance.ReturnsRecord(new ProviderContracts.AttendanceResponse(_attendance, _event, Guid.NewGuid(), _student, DateTimeOffset.UtcNow));

    [Fact]
    public async Task Submit_AttendanceConfirmsCallersRecord_Returns201AndForwardsToken()
    {
        AttendanceReturnsOwnRecord();
        var token = FeedbackWithStubAttendanceFactory.Token(_student);

        var response = await SubmitAsync(token);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<FeedbackResponse>();
        Assert.Equal(_attendance, body!.AttendanceId);
        var forwarded = factory.Attendance.Requests.Last();
        Assert.Equal(token, forwarded.Headers.Authorization!.Parameter);
    }

    [Fact]
    public async Task Submit_NonMemberRole_Returns403WithoutVerifyingAttendanceOrStoringFeedback()
    {
        AttendanceReturnsOwnRecord();
        var requestsBefore = factory.Attendance.Requests.Count;
        var nonMember = FeedbackWithStubAttendanceFactory.Token(_student, role: "guest");

        using var denied = await SubmitAsync(nonMember);

        Assert.Equal(HttpStatusCode.Forbidden, denied.StatusCode);
        Assert.Equal(requestsBefore, factory.Attendance.Requests.Count);
        using var reader = factory.CreateClient();
        var summary = await reader.GetFromJsonAsync<FeedbackSummaryResponse>($"/events/{_event}/feedback-summary");
        Assert.NotNull(summary);
        Assert.Equal(0, summary.ResponseCount);

        using var created = await SubmitAsync();
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
    }

    [Fact]
    public async Task Submit_SomeoneElsesAttendanceRecord_Returns400AttendanceNotFound()
    {
        factory.Attendance.ReturnsRecord(new ProviderContracts.AttendanceResponse(_attendance, _event, Guid.NewGuid(), Guid.NewGuid(), DateTimeOffset.UtcNow));

        var response = await SubmitAsync();

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("attendance_not_found", (await response.Content.ReadFromJsonAsync<ApiErrorResponse>())!.Code);
    }

    [Fact]
    public async Task Submit_AttendanceRefusesCaller_Returns403()
    {
        factory.Attendance.ReturnsError(HttpStatusCode.Forbidden, "forbidden");

        var response = await SubmitAsync();

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Equal("attendance_forbidden", (await response.Content.ReadFromJsonAsync<ApiErrorResponse>())!.Code);
    }

    [Fact]
    public async Task Submit_AttendanceRecordMissing_Returns400()
    {
        factory.Attendance.ReturnsError(HttpStatusCode.NotFound, "attendance_not_found");

        var response = await SubmitAsync();

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("attendance_not_found", (await response.Content.ReadFromJsonAsync<ApiErrorResponse>())!.Code);
    }

    [Fact]
    public async Task Submit_AttendanceDown_Returns503WithoutLeakingDetails()
    {
        factory.Attendance.IsDown();

        var response = await SubmitAsync();

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        var raw = await response.Content.ReadAsStringAsync();
        Assert.Contains("dependency_unavailable", raw);
        Assert.DoesNotContain("5105", raw);
        Assert.DoesNotContain("attendance.internal", raw);
        Assert.DoesNotContain("Connection refused", raw);
        Assert.DoesNotContain("Bearer", raw);
    }

    [Fact]
    public async Task Submit_AttendanceReturnsGarbage_Returns503AndStoresNothing()
    {
        factory.Attendance.ReturnsRaw("<html>oops</html>", "text/html");

        var response = await SubmitAsync();
        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);

        // A later successful submit for the same attendance isn't blocked as a duplicate.
        AttendanceReturnsOwnRecord();
        Assert.Equal(HttpStatusCode.Created, (await SubmitAsync()).StatusCode);
    }
}
