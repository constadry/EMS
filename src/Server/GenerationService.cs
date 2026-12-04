public sealed class GenerationService(
    CodeStore store, CodeGenerator generator, ServerSettings settings,
    ILogger<GenerationService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await store.InitializeAsync(stoppingToken);
                using var timer = new PeriodicTimer(TimeSpan.FromMilliseconds(settings.IntervalMs));
                while (await timer.WaitForNextTickAsync(stoppingToken))
                {
                    while (!await store.AddAsync(generator.Generate(), stoppingToken)) { }
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "Ошибка записи в PostgreSQL; повтор через {Delay} мс", settings.RetryDelayMs);
                await Task.Delay(settings.RetryDelayMs, stoppingToken);
            }
        }
    }
}
