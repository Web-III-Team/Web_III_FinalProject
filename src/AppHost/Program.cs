using Aspire.Hosting.ApplicationModel;
using Aspire.Hosting.Dotnet;
using Aspire.Hosting.Azure;
using Azure.Provisioning.AppContainers;

var builder = DistributedApplication.CreateBuilder(args);
var local = builder.ExecutionContext.IsRunMode;
const int clientPort = 5175;
// Local browser ports for the other three clients. Distinct from 5175 and from the standalone
// dev ports (Venues 5173, Feedback 5174, Profile's second origin 5177).
const int venuesClientPort = 5176;
const int feedbackClientPort = 5178;
const int clubsClientPort = 5179;

if (!local)
{
    // Selected after checking the repository, at Dylan's request. These are
    // non-secret defaults and can be overridden with AppHost parameters.
    builder.AddAzureEnvironment()
        .WithResourceGroup(builder.AddParameter("azure-resource-group", "rg-webiii-m5"))
        .WithLocation(builder.AddParameter("azure-location", "canadacentral"));
    // Explicitly provision Standard consumption via infra/azure first: Express
    // cannot host this application's internal discovery and .NET configuration.
    builder.AddAzureContainerAppEnvironment("aca-env")
        .WithDashboard(false)
        .PublishAsExisting("acaenv-m5-standard", resourceGroup: null);
}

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
else
{
    // Vite variables are build-time values. Serve the built client with public
    // runtime configuration; server-side credentials never reach this resource.
    client.PublishAsNodeServer("dist/server.mjs", outputPath: "dist")
        .WithExternalHttpEndpoints()
        .PublishAsAzureContainerApp((_, app) =>
        {
            app.Configuration.Ingress.AllowInsecure = false;
            app.Template.Scale.MinReplicas = 0;
            app.Template.Scale.MaxReplicas = 1;
        })
        .WithEnvironment("VITE_REGISTRATION_API_URL", registration.GetEndpoint("http"))
        .WithEnvironment("VITE_ATTENDANCE_API_URL", attendance.GetEndpoint("http"))
        .WithEnvironment("VITE_PROFILE_API_URL", profile.GetEndpoint("http"));

    // Supplied independently to avoid a frontend/backend deployment dependency cycle.
    // First deployment must use a known HTTPS origin; update it to the actual
    // client origin before accepting any browser/demo verification.
    var clientOrigin = builder.AddParameter("client-origin");
    registration.WithExternalHttpEndpoints()
        .WithEnvironment("Client__AllowedOrigins__0", clientOrigin);
    attendance.WithExternalHttpEndpoints()
        .WithEnvironment("Client__AllowedOrigins__0", clientOrigin);
    profile.WithExternalHttpEndpoints()
        .WithEnvironment("Cors__AllowedOrigins__0", clientOrigin);
}

// ── The other three browser clients (Venue Booking, Event Feedback, Clubs & Events) ─────────────
// Each receives only public settings: the Supabase project URL, the publishable key and its API
// URL(s). The publishable key is passed under the name each client already reads.
var venuesClient = builder.AddViteApp("venues-client", "../Venues.Client")
    .WithNpm(installCommand: "ci")
    .WithReference(venues)
    .WithEnvironment("VITE_SUPABASE_URL", supabaseUrl)
    .WithEnvironment("VITE_SUPABASE_ANON_KEY", publishableKey);

var feedbackClient = builder.AddViteApp("feedback-client", "../Feedback.Client")
    .WithNpm(installCommand: "ci")
    .WithReference(feedback)
    .WithEnvironment("VITE_SUPABASE_URL", supabaseUrl)
    .WithEnvironment("VITE_SUPABASE_ANON_KEY", publishableKey);

var clubsClient = builder.AddViteApp("clubs-client", "../ClubsEvents.Client")
    .WithNpm(installCommand: "ci")
    .WithReference(clubs)
    .WithReference(events)
    .WithEnvironment("VITE_SUPABASE_URL", supabaseUrl)
    .WithEnvironment("VITE_SUPABASE_ANON_KEY", publishableKey);

if (local)
{
    venuesClient.WithEndpoint("http", endpoint => endpoint.Port = venuesClientPort)
        .WithHttpHealthCheck("/")
        .WithEnvironment("VITE_VENUES_API_URL", venues.GetEndpoint("http"))
        .WaitFor(venues);
    feedbackClient.WithEndpoint("http", endpoint => endpoint.Port = feedbackClientPort)
        .WithHttpHealthCheck("/")
        .WithEnvironment("VITE_FEEDBACK_API_URL", feedback.GetEndpoint("http"))
        .WaitFor(feedback);
    // The Clubs & Events client keeps its same-origin Vite proxy locally (/api/clubs, /api/events),
    // pointed at the AppHost's endpoints, so its local browser calls need no CORS.
    clubsClient.WithEndpoint("http", endpoint => endpoint.Port = clubsClientPort)
        .WithHttpHealthCheck("/")
        .WithEnvironment("CLUBS_API_TARGET", clubs.GetEndpoint("http"))
        .WithEnvironment("EVENTS_API_TARGET", events.GetEndpoint("http"))
        .WaitFor(clubs)
        .WaitFor(events);

    // Venues and Feedback are called cross-origin by their clients. Index 1 keeps each API's
    // standalone Development origin (index 0 in appsettings.Development.json).
    venues.WithEnvironment("Cors__AllowedOrigins__1", "http://localhost:" + venuesClientPort);
    feedback.WithEnvironment("Cors__AllowedOrigins__1", "http://localhost:" + feedbackClientPort);
}
else
{
    // Same production pattern as the main client: a small Node server serves the build and
    // /runtime-config.js with only the client's public keys.
    venuesClient.PublishAsNodeServer("dist/server.mjs", outputPath: "dist")
        .WithExternalHttpEndpoints()
        .PublishAsAzureContainerApp(ConfigureClientApp)
        .WithEnvironment("VITE_VENUES_API_URL", venues.GetEndpoint("http"));
    feedbackClient.PublishAsNodeServer("dist/server.mjs", outputPath: "dist")
        .WithExternalHttpEndpoints()
        .PublishAsAzureContainerApp(ConfigureClientApp)
        .WithEnvironment("VITE_FEEDBACK_API_URL", feedback.GetEndpoint("http"));
    clubsClient.PublishAsNodeServer("dist/server.mjs", outputPath: "dist")
        .WithExternalHttpEndpoints()
        .PublishAsAzureContainerApp(ConfigureClientApp)
        .WithEnvironment("VITE_CLUBS_API_URL", clubs.GetEndpoint("http"))
        .WithEnvironment("VITE_EVENTS_API_URL", events.GetEndpoint("http"));

    // Supplied independently, like client-origin, to avoid a client/API deployment cycle. The first
    // deployment uses any known HTTPS origin; set each to its client's real origin before demoing.
    var venuesClientOrigin = builder.AddParameter("venues-client-origin");
    var feedbackClientOrigin = builder.AddParameter("feedback-client-origin");
    var clubsClientOrigin = builder.AddParameter("clubs-client-origin");
    venues.WithExternalHttpEndpoints()
        .WithEnvironment("Cors__AllowedOrigins__0", venuesClientOrigin);
    feedback.WithExternalHttpEndpoints()
        .WithEnvironment("Cors__AllowedOrigins__0", feedbackClientOrigin);
    clubs.WithExternalHttpEndpoints()
        .WithEnvironment("Cors__AllowedOrigins__0", clubsClientOrigin);
    events.WithExternalHttpEndpoints()
        .WithEnvironment("Cors__AllowedOrigins__0", clubsClientOrigin);
}

builder.Build().Run();

// Browser clients: HTTPS only, scale to zero when idle, one replica.
static void ConfigureClientApp(AzureResourceInfrastructure infrastructure, ContainerApp app)
{
    app.Configuration.Ingress.AllowInsecure = false;
    app.Template.Scale.MinReplicas = 0;
    app.Template.Scale.MaxReplicas = 1;
}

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
        api.WithReference(builder.AddConnectionString($"{name}-connection"), connectionName)
            .WithEnvironment("ASPNETCORE_ENVIRONMENT", "Production")
            .WithEndpoint("http", endpoint => endpoint.TargetPort = 8080)
            .WithEnvironment("AllowedHosts",
                ReferenceExpression.Create($"{api.GetEndpoint("http").Property(EndpointProperty.Host)};localhost"))
            .PublishAsAzureContainerApp((_, app) =>
            {
                app.Configuration.Ingress.AllowInsecure = false;
                // Let idle demo services scale down. Keep Profile warm so an
                // ordinary idle period does not discard its per-instance limiter.
                app.Template.Scale.MinReplicas = name == "profile" ? 1 : 0;
                // Limiting is per instance; one replica preserves the documented
                // demo limit. A distributed limiter is required before scaling.
                app.Template.Scale.MaxReplicas = 1;
                var container = app.Template.Containers[0].Value
                    ?? throw new InvalidOperationException("The API container is missing from the Azure model.");
                container.Probes.Add(Probe(ContainerAppProbeType.Liveness, "/alive"));
                container.Probes.Add(Probe(ContainerAppProbeType.Readiness, "/health"));
            });
    }

    if (hasInMemoryMode)
    {
        api.WithEnvironment($"{project}__UseInMemory", "false");
    }

    return api;
}

static ContainerAppProbe Probe(ContainerAppProbeType type, string path) => new()
{
    ProbeType = type,
    HttpGet = new ContainerAppHttpRequestInfo
    {
        Path = path,
        Port = 8080,
        HttpHeaders = { new ContainerAppHttpHeaderInfo { Name = "Host", Value = "localhost" } }
    },
    InitialDelaySeconds = 10,
    PeriodSeconds = 10,
    TimeoutSeconds = 2,
    FailureThreshold = 3
};

void Connect(IResourceBuilder<DotnetProjectResource> caller,
    IResourceBuilder<DotnetProjectResource> target, string configurationKey)
{
    caller.WithReference(target);
    if (local)
        caller.WithEnvironment(configurationKey, $"https+http://{target.Resource.Name}");
    else
        caller.WithEnvironment(configurationKey,
            ReferenceExpression.Create($"https://{target.GetEndpoint("http").Property(EndpointProperty.Host)}"));
}
