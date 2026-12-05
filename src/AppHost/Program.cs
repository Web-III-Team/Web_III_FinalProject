using Aspire.Hosting.ApplicationModel;
using Aspire.Hosting.Dotnet;

var builder = DistributedApplication.CreateBuilder(args);
var local = builder.ExecutionContext.IsRunMode;
const int clientPort = 5175;

var authority = Parameter("auth-authority");
var audience = Parameter("auth-audience");
var supabaseUrl = Parameter("supabase-url");
var publishableKey = Parameter("supabase-publishable-key");
var oauthClientId = Parameter("oauth-client-id");
var serviceRoleKey = Parameter("supabase-service-role-key", secret: true);

var databaseSetup = local
    ? builder.AddDotnetProject("database-setup", "../../tools/AppHost.DatabaseSetup/AppHost.DatabaseSetup.csproj")
    : null;

var clubs = Api("clubs", "Clubs", "ClubsDb");
var events = Api("events", "Events", "EventsDb");
var registration = Api("registration", "Registration", "Registration", hasInMemoryMode: true);
var attendance = Api("attendance", "Attendance", "Attendance", hasInMemoryMode: true);
var venues = Api("venues", "Venues", "VenuesDb", hasInMemoryMode: true);
var feedback = Api("feedback", "Feedback", "FeedbackDb", hasInMemoryMode: true)
    .WithEnvironment("Feedback__AllowUnverifiedAttendance", "false");
var profile = Api("profile", "Profile", "ProfileDb", hasInMemoryMode: true)
    .WithEnvironment("Supabase__Url", supabaseUrl)
    .WithEnvironment("Supabase__ServiceRoleKey", serviceRoleKey);

Connect(events, clubs, "Services__Clubs__BaseUrl");
Connect(registration, events, "EventPlanning__BaseUrl");
Connect(attendance, events, "EventPlanning__BaseUrl");
Connect(attendance, registration, "Registration__BaseUrl");
Connect(feedback, attendance, "Services__Attendance__BaseUrl");

var client = builder.AddViteApp("client", "../ClubEvents.Client")
    .WithNpm(installCommand: "ci")
    .WithReference(registration)
    .WithReference(attendance)
    .WithReference(profile)
    .WithEnvironment("VITE_SUPABASE_URL", supabaseUrl)
    .WithEnvironment("VITE_SUPABASE_PUBLISHABLE_KEY", publishableKey)
    .WithEnvironment("VITE_OAUTH_CLIENT_ID", oauthClientId);

if (local)
{
    client.WithEndpoint("http", endpoint => endpoint.Port = clientPort)
        .WithHttpHealthCheck("/")
        .WithEnvironment("VITE_REGISTRATION_API_URL", registration.GetEndpoint("http"))
        .WithEnvironment("VITE_ATTENDANCE_API_URL", attendance.GetEndpoint("http"))
        .WithEnvironment("VITE_PROFILE_API_URL", profile.GetEndpoint("http"))
        .WaitFor(registration)
        .WaitFor(attendance)
        .WaitFor(profile);
}

builder.Build().Run();

IResourceBuilder<ParameterResource> Parameter(string name, bool secret = false)
{
    var parameter = builder.AddParameter(name, secret: secret);
    return local ? parameter.AsOptional() : parameter;
}

IResourceBuilder<DotnetProjectResource> Api(
    string name, string project, string connectionName, bool hasInMemoryMode = false)
{
    var api = builder.AddDotnetProject(name, $"../{project}.Api/{project}.Api.csproj",
            options => options.ExcludeLaunchProfile = true)
        .WithHttpEndpoint()
        .WithHttpHealthCheck("/health")
        .WithEnvironment("Auth__Authority", authority)
        .WithEnvironment("Auth__Audience", audience);

    if (databaseSetup is not null)
    {
        var database = builder.AddPostgres($"{name}-pg")
            .WithDataVolume()
            .AddDatabase($"{name}-db", databaseName: name);

        databaseSetup.WithReference(database, connectionName).WaitFor(database);
        api.WithReference(database, connectionName)
            .WaitForCompletion(databaseSetup)
            .WithEnvironment("ASPNETCORE_ENVIRONMENT", "Development");
    }
    else
    {
        api.WithReference(builder.AddConnectionString(connectionName));
    }

    if (hasInMemoryMode)
    {
        api.WithEnvironment($"{project}__UseInMemory", "false");
    }

    return api;
}

void Connect(IResourceBuilder<DotnetProjectResource> caller,
    IResourceBuilder<DotnetProjectResource> target, string configurationKey)
{
    var scheme = local ? "https+http" : "https";
    caller.WithReference(target)
        .WithEnvironment(configurationKey, $"{scheme}://{target.Resource.Name}");
}
