using Npgsql;
using Server.Configuration;
using Server.Data;
using Server.Marking;
using Server.Tcp;

var builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings
{
    Args = args,
    ContentRootPath = AppContext.BaseDirectory
});
builder.Services.AddServerOptions(builder.Configuration);
builder.Services.AddSingleton(_ => NpgsqlDataSource.Create(
    builder.Configuration.GetConnectionString("Database")
    ?? throw new InvalidOperationException("Не задана строка подключения ConnectionStrings:Database")));
builder.Services.AddSingleton<CodeStore>();
builder.Services.AddSingleton<CodeGenerator>();
builder.Services.AddHostedService<GenerationService>();
builder.Services.AddHostedService<TcpServerService>();
await builder.Build().RunAsync();
