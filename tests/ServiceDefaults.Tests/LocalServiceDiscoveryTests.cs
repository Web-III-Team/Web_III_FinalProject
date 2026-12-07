using Microsoft.Extensions.Hosting;

namespace ServiceDefaults.Tests;

public sealed class LocalServiceDiscoveryTests
{
    [Theory]
    [InlineData("Development", "https+http://clubs", true)]
    [InlineData("Development", "https+http://clubs/", true)]
    [InlineData("Production", "https+http://clubs", false)]
    [InlineData("Development", "https+http://events", false)]
    [InlineData("Development", "https+http://clubs:8080", false)]
    [InlineData("Development", "https+http://clubs/other", false)]
    [InlineData("Development", "https+http://user@clubs", false)]
    [InlineData("Development", "https+http://clubs?query=1", false)]
    [InlineData("Development", "https+http://clubs#fragment", false)]
    public void AcceptsOnlyTheExpectedLocalAspireEndpoint(string environment, string url, bool expected)
    {
        var host = Host.CreateEmptyApplicationBuilder(new HostApplicationBuilderSettings
        {
            EnvironmentName = environment
        });

        Assert.Equal(expected, host.Environment.IsLocalAspireEndpoint(new Uri(url), "clubs"));
    }
}
