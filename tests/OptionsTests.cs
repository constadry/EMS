using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Xunit;
using ClientConfiguration = Client.Configuration;
using ServerConfiguration = Server.Configuration;

public sealed class OptionsTests
{
    [Fact]
    public async Task ServerBindsOptionsFromConfiguration()
    {
        var builder = CreateBuilder(new Dictionary<string, string?>
        {
            ["Tcp:Address"] = "127.0.0.1",
            ["Tcp:Port"] = "6000",
            ["Tcp:AcknowledgmentTimeoutMs"] = "10000",
            ["Generator:IntervalMs"] = "750",
            ["Retry:DelayMs"] = "1000"
        });
        ServerConfiguration.OptionsExtensions.AddServerOptions(builder.Services, builder.Configuration);
        using var host = builder.Build();
        await host.StartAsync();
        Assert.Equal(6000, host.Services.GetRequiredService<IOptions<ServerConfiguration.TcpOptions>>().Value.Port);
        Assert.Equal(750, host.Services.GetRequiredService<IOptions<ServerConfiguration.GeneratorOptions>>().Value.IntervalMs);
        await host.StopAsync();
    }

    [Theory]
    [InlineData("Tcp:Address", "not-an-ip")]
    [InlineData("Tcp:Port", "0")]
    [InlineData("Tcp:AcknowledgmentTimeoutMs", "0")]
    [InlineData("Generator:IntervalMs", "0")]
    [InlineData("Retry:DelayMs", "0")]
    public async Task ServerRejectsInvalidOptionsAtStartup(string key, string value)
    {
        var settings = new Dictionary<string, string?>
        {
            ["Tcp:Address"] = "127.0.0.1",
            ["Tcp:Port"] = "5000",
            ["Tcp:AcknowledgmentTimeoutMs"] = "10000",
            ["Generator:IntervalMs"] = "500",
            ["Retry:DelayMs"] = "2000"
        };
        settings[key] = value;
        var builder = CreateBuilder(settings);
        ServerConfiguration.OptionsExtensions.AddServerOptions(builder.Services, builder.Configuration);
        using var host = builder.Build();
        await Assert.ThrowsAsync<OptionsValidationException>(() => host.StartAsync());
    }

    [Theory]
    [InlineData("Tcp:Host", "")]
    [InlineData("Tcp:Port", "65536")]
    [InlineData("Output:Path", "")]
    [InlineData("Retry:DelayMs", "0")]
    public async Task ClientRejectsInvalidOptionsAtStartup(string key, string value)
    {
        var settings = new Dictionary<string, string?>
        {
            ["Tcp:Host"] = "localhost",
            ["Tcp:Port"] = "5000",
            ["Output:Path"] = "data/codes.txt",
            ["Retry:DelayMs"] = "2000"
        };
        settings[key] = value;
        var builder = CreateBuilder(settings);
        ClientConfiguration.OptionsExtensions.AddClientOptions(builder.Services, builder.Configuration);
        using var host = builder.Build();
        await Assert.ThrowsAsync<OptionsValidationException>(() => host.StartAsync());
    }

    private static HostApplicationBuilder CreateBuilder(Dictionary<string, string?> settings)
    {
        var builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings { DisableDefaults = true });
        builder.Configuration.AddInMemoryCollection(settings);
        return builder;
    }
}
