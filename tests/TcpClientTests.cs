using System.Net;
using System.Net.Sockets;
using System.Text;
using Client.Configuration;
using Client.Tcp;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Xunit;

public sealed class TcpClientTests
{
    [Fact]
    public async Task ReceivesSplitAndCombinedMessagesAndAcknowledgesDuplicates()
    {
        var path = Path.Combine(Path.GetTempPath(), $"marking-{Guid.NewGuid():N}.txt");
        var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var port = ((IPEndPoint)listener.LocalEndpoint).Port;
        var service = CreateService(path, port);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        try
        {
            await service.StartAsync(timeout.Token);
            using var connection = await listener.AcceptTcpClientAsync(timeout.Token);
            await using var stream = connection.GetStream();
            await stream.WriteAsync(Encoding.UTF8.GetBytes("fir"), timeout.Token);
            await stream.WriteAsync(Encoding.UTF8.GetBytes("st\r"), timeout.Token);
            await stream.WriteAsync(Encoding.UTF8.GetBytes("\nsecond\nfirst\n"), timeout.Token);
            using var reader = new StreamReader(stream, Encoding.UTF8, false, leaveOpen: true);
            Assert.Equal("first", await reader.ReadLineAsync(timeout.Token));
            Assert.Equal("second", await reader.ReadLineAsync(timeout.Token));
            Assert.Equal("first", await reader.ReadLineAsync(timeout.Token));
            await using var observed = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            using var fileReader = new StreamReader(observed);
            Assert.Equal("first\nsecond\n", await fileReader.ReadToEndAsync(timeout.Token));
        }
        finally
        {
            await service.StopAsync(CancellationToken.None);
            service.Dispose();
            listener.Stop();
            File.Delete(path);
        }
    }

    [Fact]
    public async Task DiscardsIncompleteMessageAndReceivesItAfterReconnect()
    {
        var path = Path.Combine(Path.GetTempPath(), $"marking-{Guid.NewGuid():N}.txt");
        var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var port = ((IPEndPoint)listener.LocalEndpoint).Port;
        var service = CreateService(path, port);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        try
        {
            await service.StartAsync(timeout.Token);
            using var firstConnection = await listener.AcceptTcpClientAsync(timeout.Token);
            var firstStream = firstConnection.GetStream();
            await firstStream.WriteAsync(Encoding.UTF8.GetBytes("first\nincomplete"), timeout.Token);
            using var firstReader = new StreamReader(firstStream, Encoding.UTF8, false, leaveOpen: true);
            Assert.Equal("first", await firstReader.ReadLineAsync(timeout.Token));
            firstConnection.Client.Shutdown(SocketShutdown.Send);

            using var secondConnection = await listener.AcceptTcpClientAsync(timeout.Token);
            await using var stream = secondConnection.GetStream();
            await stream.WriteAsync(Encoding.UTF8.GetBytes("incomplete-code\n"), timeout.Token);
            using var reader = new StreamReader(stream, Encoding.UTF8, false, leaveOpen: true);
            Assert.Equal("incomplete-code", await reader.ReadLineAsync(timeout.Token));
            await using var observed = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            using var fileReader = new StreamReader(observed);
            Assert.Equal("first\nincomplete-code\n", await fileReader.ReadToEndAsync(timeout.Token));
        }
        finally
        {
            await service.StopAsync(CancellationToken.None);
            service.Dispose();
            listener.Stop();
            File.Delete(path);
        }
    }

    private static TcpClientService CreateService(string path, int port) => new(
        Options.Create(new TcpOptions { Host = "127.0.0.1", Port = port }),
        Options.Create(new OutputOptions { Path = path }),
        Options.Create(new RetryOptions { DelayMs = 100 }),
        NullLogger<TcpClientService>.Instance);
}
