namespace Microsoft.Extensions.Hosting;

public static class LocalServiceDiscovery
{
    public static bool IsLocalAspireEndpoint(this IHostEnvironment environment, Uri address, string serviceName) =>
        environment.IsDevelopment() &&
        address.Scheme == "https+http" &&
        address.Host.Equals(serviceName, StringComparison.OrdinalIgnoreCase) &&
        address.IsDefaultPort &&
        address.AbsolutePath is "" or "/" &&
        address.UserInfo.Length == 0 &&
        address.Query.Length == 0 &&
        address.Fragment.Length == 0;
}
