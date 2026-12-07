using System.Net.Sockets;
using System.Text;
using Client.Configuration;
using Client.Storage;
using Microsoft.Extensions.Options;

namespace Client.Tcp;

public sealed class TcpClientService(
    IOptions<TcpOptions> tcpOptions, IOptions<OutputOptions> outputOptions,
    IOptions<RetryOptions> retryOptions, ILogger<TcpClientService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await using var file = await CodeFile.OpenAsync(outputOptions.Value.Path, stoppingToken);
                while (!stoppingToken.IsCancellationRequested)
                {
                    try
                    {
                        using var client = new TcpClient();
                        client.Client.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.KeepAlive, true);
                        client.Client.SetSocketOption(SocketOptionLevel.Tcp, SocketOptionName.TcpKeepAliveTime, tcpOptions.Value.KeepAliveTimeSeconds);
                        client.Client.SetSocketOption(SocketOptionLevel.Tcp, SocketOptionName.TcpKeepAliveInterval, tcpOptions.Value.KeepAliveIntervalSeconds);
                        client.Client.SetSocketOption(SocketOptionLevel.Tcp, SocketOptionName.TcpKeepAliveRetryCount, tcpOptions.Value.KeepAliveRetryCount);
                        await client.ConnectAsync(tcpOptions.Value.Host, tcpOptions.Value.Port, stoppingToken);
                        logger.LogInformation("Подключено к {Host}:{Port}", tcpOptions.Value.Host, tcpOptions.Value.Port);
                        await ReceiveAsync(client, file, stoppingToken);
                        logger.LogWarning("Сервер закрыл соединение");
                    }
                    catch (FileWriteException) { throw; }
                    catch (Exception ex) when (ex is IOException or SocketException)
                    {
                        logger.LogWarning(ex, "Ошибка соединения; повтор через {Delay} мс", retryOptions.Value.DelayMs);
                    }
                    await Task.Delay(retryOptions.Value.DelayMs, stoppingToken);
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
            catch (Exception ex) when (ex is IOException or SocketException or UnauthorizedAccessException)
            {
                logger.LogWarning(ex, "Ошибка соединения или файла; повтор через {Delay} мс", retryOptions.Value.DelayMs);
            }
            await Task.Delay(retryOptions.Value.DelayMs, stoppingToken);
        }
    }

    private static async Task ReceiveAsync(TcpClient client, CodeFile file, CancellationToken token)
    {
        await using var stream = client.GetStream();
        using var reader = new StreamReader(stream, Encoding.UTF8, false, leaveOpen: true);
        await using var writer = new StreamWriter(stream, new UTF8Encoding(false), leaveOpen: true) { AutoFlush = true };
        var buffer = new char[1024];
        var message = new StringBuilder();
        int read;
        while ((read = await reader.ReadAsync(buffer.AsMemory(), token)) > 0)
        {
            for (var i = 0; i < read; i++)
            {
                if (buffer[i] != '\n')
                {
                    message.Append(buffer[i]);
                    continue;
                }

                if (message.Length > 0 && message[message.Length - 1] == '\r')
                    message.Length--;
                var code = message.ToString();
                message.Clear();
                try { await file.AppendIfNewAsync(code, token); }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
                {
                    throw new FileWriteException(ex);
                }
                await writer.WriteLineAsync(code.AsMemory(), token);
            }
        }
    }

    private sealed class FileWriteException(Exception innerException)
        : IOException("Ошибка записи файла", innerException);
}
