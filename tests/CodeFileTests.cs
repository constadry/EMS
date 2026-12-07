using Client.Storage;
using Xunit;

public sealed class CodeFileTests
{
    [Fact]
    public async Task RemovesIncompleteLineAndDoesNotAppendDuplicates()
    {
        var path = Path.Combine(Path.GetTempPath(), $"marking-{Guid.NewGuid():N}.txt");
        try
        {
            await File.WriteAllTextAsync(path, "first\npartial");
            await using (var file = await CodeFile.OpenAsync(path, CancellationToken.None))
            {
                await file.AppendIfNewAsync("first", CancellationToken.None);
                await file.AppendIfNewAsync("second", CancellationToken.None);
            }
            await using (var file = await CodeFile.OpenAsync(path, CancellationToken.None))
                await file.AppendIfNewAsync("second", CancellationToken.None);
            Assert.Equal("first\nsecond\n", await File.ReadAllTextAsync(path));
        }
        finally
        {
            File.Delete(path);
        }
    }
}
