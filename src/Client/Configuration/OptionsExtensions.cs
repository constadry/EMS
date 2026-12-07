namespace Client.Configuration;

public static class OptionsExtensions
{
    public static IServiceCollection AddClientOptions(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<TcpOptions>()
            .Bind(configuration.GetSection("Tcp"))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.AddOptions<OutputOptions>()
            .Bind(configuration.GetSection("Output"))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.AddOptions<RetryOptions>()
            .Bind(configuration.GetSection("Retry"))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        return services;
    }
}
