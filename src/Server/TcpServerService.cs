using System.Net;
using System.Net.Sockets;
using System.Text;

public sealed class TcpServerService(
    CodeStore store, ServerSettings settings, ILogger<TcpServerService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var listener = new TcpListener(IPAddress.Parse(settings.Address), settings.Port);
        listener.Start();
        logger.LogInformation("TCP-сервер слушает {Address}:{Port}", settings.Address, settings.Port);
        try
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                using var client = await listener.AcceptTcpClientAsync(stoppingToken);
                logger.LogInformation("Клиент подключён");
                try { await ServeAsync(client, stoppingToken); }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
                catch (Exception ex) when (ex is IOException or SocketException or Npgsql.NpgsqlException)
                {
                    logger.LogWarning(ex, "Соединение или доступ к базе прерван; ожидание клиента");
                }
                finally { logger.LogInformation("Клиент отключён"); }
            }
        }
        finally { listener.Stop(); }
    }

    private async Task ServeAsync(TcpClient client, CancellationToken token)
    {
        await using var stream = client.GetStream();
        using var reader = new StreamReader(stream, Encoding.UTF8, false, leaveOpen: true);
        await using var writer = new StreamWriter(stream, new UTF8Encoding(false), leaveOpen: true) { AutoFlush = true };
        while (!token.IsCancellationRequested)
        {
            var code = await store.GetPendingAsync(token);
            if (code is null)
            {
                await Task.Delay(200, token);
                continue;
            }
            await writer.WriteLineAsync(code.AsMemory(), token);
            var acknowledgment = await reader.ReadLineAsync(token);
            if (acknowledgment is null) return;
            if (acknowledgment != code) throw new IOException("Неверное подтверждение клиента");
            await store.MarkDeliveredAsync(code, token);
        }
    }
}
