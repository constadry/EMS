using Npgsql;

var builder = Host.CreateApplicationBuilder(args);
builder.Services.AddSingleton(new ServerSettings(
    builder.Configuration["Tcp:Address"] ?? "0.0.0.0",
    int.Parse(builder.Configuration["Tcp:Port"] ?? "5000"),
    int.Parse(builder.Configuration["Generator:IntervalMs"] ?? "500"),
    int.Parse(builder.Configuration["Retry:DelayMs"] ?? "2000")));
builder.Services.AddSingleton(_ => NpgsqlDataSource.Create(
    builder.Configuration.GetConnectionString("Database")
    ?? "Host=localhost;Port=5432;Database=marking;Username=marking;Password=marking"));
builder.Services.AddSingleton<CodeStore>();
builder.Services.AddSingleton<CodeGenerator>();
builder.Services.AddHostedService<GenerationService>();
builder.Services.AddHostedService<TcpServerService>();
await builder.Build().RunAsync();
