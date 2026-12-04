using System.Net;
using System.Net.Sockets;
using System.Text;
using Microsoft.Extensions.Logging.Abstractions;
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
        var service = new TcpClientService(new ClientSettings("127.0.0.1", port, path, 100),
            NullLogger<TcpClientService>.Instance);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        try
        {
            await service.StartAsync(timeout.Token);
            using var connection = await listener.AcceptTcpClientAsync(timeout.Token);
            await using var stream = connection.GetStream();
            await stream.WriteAsync(Encoding.UTF8.GetBytes("fir"), timeout.Token);
            await stream.WriteAsync(Encoding.UTF8.GetBytes("st\nsecond\nfirst\n"), timeout.Token);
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
}
