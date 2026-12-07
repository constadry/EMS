using Npgsql;

namespace Server.Data;

public sealed class CodeStore(NpgsqlDataSource dataSource)
{
    private readonly TaskCompletionSource initialized = new(TaskCreationOptions.RunContinuationsAsynchronously);

    public Task WaitForInitializationAsync(CancellationToken token) => initialized.Task.WaitAsync(token);

    public async Task InitializeAsync(CancellationToken token)
    {
        const string sql = """
            CREATE TABLE IF NOT EXISTS marking_codes (
                id bigint GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
                code text NOT NULL UNIQUE,
                delivered boolean NOT NULL DEFAULT false
            );
            CREATE INDEX IF NOT EXISTS ix_marking_codes_pending
                ON marking_codes (id) WHERE delivered = false;
            """;
        await using var command = dataSource.CreateCommand(sql);
        await command.ExecuteNonQueryAsync(token);
        initialized.TrySetResult();
    }

    public async Task<bool> AddAsync(string code, CancellationToken token)
    {
        await using var command = dataSource.CreateCommand(
            "INSERT INTO marking_codes (code) VALUES ($1) ON CONFLICT (code) DO NOTHING");
        command.Parameters.AddWithValue(code);
        return await command.ExecuteNonQueryAsync(token) == 1;
    }

    public async Task<string?> GetPendingAsync(CancellationToken token)
    {
        await using var command = dataSource.CreateCommand(
            "SELECT code FROM marking_codes WHERE NOT delivered ORDER BY id LIMIT 1");
        return (string?)await command.ExecuteScalarAsync(token);
    }

    public async Task MarkDeliveredAsync(string code, CancellationToken token)
    {
        await using var command = dataSource.CreateCommand(
            "UPDATE marking_codes SET delivered = true WHERE code = $1");
        command.Parameters.AddWithValue(code);
        await command.ExecuteNonQueryAsync(token);
    }
}
