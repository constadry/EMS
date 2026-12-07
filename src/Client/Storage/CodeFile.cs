using System.Text;

namespace Client.Storage;

public sealed class CodeFile : IAsyncDisposable
{
    private readonly FileStream stream;
    private readonly HashSet<string> codes = new(StringComparer.Ordinal);

    private CodeFile(FileStream stream) => this.stream = stream;

    public static async Task<CodeFile> OpenAsync(string path, CancellationToken token)
    {
        var fullPath = Path.GetFullPath(path);
        Directory.CreateDirectory(Path.GetDirectoryName(fullPath)!);
        var stream = new FileStream(fullPath, FileMode.OpenOrCreate, FileAccess.ReadWrite,
            FileShare.Read, 4096, FileOptions.Asynchronous);
        var file = new CodeFile(stream);
        try
        {
            await file.RecoverAsync(token);
            return file;
        }
        catch
        {
            await stream.DisposeAsync();
            throw;
        }
    }

    private async Task RecoverAsync(CancellationToken token)
    {
        if (stream.Length > 0)
        {
            var buffer = new byte[4096];
            var position = stream.Length;
            long completeLength = 0;
            while (position > 0)
            {
                var count = (int)Math.Min(buffer.Length, position);
                position -= count;
                stream.Position = position;
                await stream.ReadExactlyAsync(buffer.AsMemory(0, count), token);
                var index = Array.LastIndexOf(buffer, (byte)'\n', count - 1, count);
                if (index < 0) continue;
                completeLength = position + index + 1;
                break;
            }
            if (completeLength != stream.Length) stream.SetLength(completeLength);
        }

        await stream.FlushAsync(token);
        stream.Flush(flushToDisk: true);
        stream.Position = 0;
        using var reader = new StreamReader(stream, Encoding.UTF8, false, leaveOpen: true);
        while (await reader.ReadLineAsync(token) is { } code) codes.Add(code);
        stream.Position = stream.Length;
    }

    public async Task AppendIfNewAsync(string code, CancellationToken token)
    {
        if (codes.Contains(code)) return;
        var bytes = Encoding.UTF8.GetBytes(code + "\n");
        await stream.WriteAsync(bytes, token);
        await stream.FlushAsync(token);
        stream.Flush(flushToDisk: true);
        codes.Add(code);
    }

    public ValueTask DisposeAsync() => stream.DisposeAsync();
}
