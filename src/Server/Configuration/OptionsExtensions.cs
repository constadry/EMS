using System.Net;

namespace Server.Configuration;

public static class OptionsExtensions
{
    public static IServiceCollection AddServerOptions(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<TcpOptions>()
            .Bind(configuration.GetSection("Tcp"))
            .ValidateDataAnnotations()
            .Validate(options => IPAddress.TryParse(options.Address, out _), "Tcp:Address должен быть IP-адресом")
            .ValidateOnStart();
        services.AddOptions<GeneratorOptions>()
            .Bind(configuration.GetSection("Generator"))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.AddOptions<RetryOptions>()
            .Bind(configuration.GetSection("Retry"))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        return services;
    }
}
