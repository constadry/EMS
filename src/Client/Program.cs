using Client.Configuration;
using Client.Tcp;

var builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings
{
    Args = args,
    ContentRootPath = AppContext.BaseDirectory
});
builder.Services.AddClientOptions(builder.Configuration);
builder.Services.AddHostedService<TcpClientService>();
await builder.Build().RunAsync();
