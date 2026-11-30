extern alias AttendanceProvider;

using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using ProviderContracts = AttendanceProvider::Attendance.Api.Contracts;

namespace Feedback.ContractTests;

/// <summary>
/// Stands in for the Attendance service. Responses are built from Attendance's real
/// <see cref="ProviderContracts.AttendanceResponse"/> type, serialized the way its Minimal API does (web JSON
/// defaults), so a provider-side rename or type change breaks these tests.
/// </summary>
public sealed class StubAttendance : HttpMessageHandler
{
    private Func<HttpRequestMessage, Task<HttpResponseMessage>> _respond = _ => Task.FromResult(new HttpResponseMessage(HttpStatusCode.InternalServerError));

    /// <summary>Every request the consumer sent.</summary>
    public List<HttpRequestMessage> Requests { get; } = [];

    /// <summary>Responds 200 with a provider record.</summary>
    public void ReturnsRecord(ProviderContracts.AttendanceResponse record) =>
        _respond = _ => Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = JsonContent.Create(record, options: new JsonSerializerOptions(JsonSerializerDefaults.Web)),
        });

    /// <summary>Responds with a provider error body and status.</summary>
    public void ReturnsError(HttpStatusCode status, string code) =>
        _respond = _ => Task.FromResult(new HttpResponseMessage(status)
        {
            Content = JsonContent.Create(new ProviderContracts.ApiErrorResponse((int)status, "provider error", code)),
        });

    /// <summary>Responds 200 with an arbitrary raw body.</summary>
    public void ReturnsRaw(string body, string mediaType = "application/json") =>
        _respond = _ => Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(body, System.Text.Encoding.UTF8, mediaType),
        });

    /// <summary>Fails like a refused connection.</summary>
    public void IsDown() => _respond = _ => throw new HttpRequestException("Connection refused (attendance.internal:5105)");

    /// <summary>Never answers, so the client's timeout fires.</summary>
    public void Hangs() => _respond = async request =>
    {
        await Task.Delay(Timeout.Infinite, CancellationToken.None).WaitAsync(TimeSpan.FromSeconds(30));
        return new HttpResponseMessage(HttpStatusCode.OK);
    };

    /// <inheritdoc />
    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
    {
        Requests.Add(request);
        var response = _respond(request);
        return await response.WaitAsync(ct);
    }
}
