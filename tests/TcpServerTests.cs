using System.Net;
using System.Net.Sockets;
using Server.Tcp;
using Xunit;

public sealed class TcpServerTests
{
    [Fact]
    public async Task StopsWaitingWhenClientDoesNotAcknowledge()
    {
        var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        try
        {
            using var client = new TcpClient();
            await client.ConnectAsync(IPAddress.Loopback, ((IPEndPoint)listener.LocalEndpoint).Port);
            using var server = await listener.AcceptTcpClientAsync();
            using var reader = new StreamReader(server.GetStream());

            await Assert.ThrowsAsync<IOException>(() =>
                TcpServerService.ReadAcknowledgmentAsync(reader, 100, CancellationToken.None));
        }
        finally
        {
            listener.Stop();
        }
    }

    [Fact]
    public async Task ShutdownCancellationIsNotReportedAsTimeout()
    {
        using var reader = new StreamReader(Stream.Null);
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            TcpServerService.ReadAcknowledgmentAsync(reader, 1000, cancellation.Token));
    }
}
