using Microsoft.Extensions.Options;
using Server.Configuration;
using Server.Data;

namespace Server.Marking;

public sealed class GenerationService(
    CodeStore store, CodeGenerator generator, IOptions<GeneratorOptions> generatorOptions,
    IOptions<RetryOptions> retryOptions,
    ILogger<GenerationService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await store.InitializeAsync(stoppingToken);
                using var timer = new PeriodicTimer(TimeSpan.FromMilliseconds(generatorOptions.Value.IntervalMs));
                while (await timer.WaitForNextTickAsync(stoppingToken))
                {
                    while (!await store.AddAsync(generator.Generate(), stoppingToken)) { }
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "Ошибка записи в PostgreSQL; повтор через {Delay} мс", retryOptions.Value.DelayMs);
                await Task.Delay(retryOptions.Value.DelayMs, stoppingToken);
            }
        }
    }
}
