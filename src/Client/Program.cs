var builder = Host.CreateApplicationBuilder(args);
builder.Services.AddSingleton(new ClientSettings(
    builder.Configuration["Tcp:Host"] ?? "localhost",
    int.Parse(builder.Configuration["Tcp:Port"] ?? "5000"),
    builder.Configuration["Output:Path"] ?? "data/codes.txt",
    int.Parse(builder.Configuration["Retry:DelayMs"] ?? "2000")));
builder.Services.AddHostedService<TcpClientService>();
await builder.Build().RunAsync();
