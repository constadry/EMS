using System.Net.Sockets;
using System.Text;

public sealed class TcpClientService(ClientSettings settings, ILogger<TcpClientService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await using var file = await CodeFile.OpenAsync(settings.OutputPath, stoppingToken);
                using var client = new TcpClient();
                await client.ConnectAsync(settings.Host, settings.Port, stoppingToken);
                logger.LogInformation("Подключено к {Host}:{Port}", settings.Host, settings.Port);
                await ReceiveAsync(client, file, stoppingToken);
                logger.LogWarning("Сервер закрыл соединение");
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
            catch (Exception ex) when (ex is IOException or SocketException or UnauthorizedAccessException)
            {
                logger.LogWarning(ex, "Ошибка соединения или файла; повтор через {Delay} мс", settings.RetryDelayMs);
            }
            await Task.Delay(settings.RetryDelayMs, stoppingToken);
        }
    }

    private static async Task ReceiveAsync(TcpClient client, CodeFile file, CancellationToken token)
    {
        await using var stream = client.GetStream();
        using var reader = new StreamReader(stream, Encoding.UTF8, false, leaveOpen: true);
        await using var writer = new StreamWriter(stream, new UTF8Encoding(false), leaveOpen: true) { AutoFlush = true };
        while (await reader.ReadLineAsync(token) is { } code)
        {
            await file.AppendIfNewAsync(code, token);
            await writer.WriteLineAsync(code.AsMemory(), token);
        }
    }
}
