using System.ComponentModel.DataAnnotations;

namespace Client.Configuration;

public sealed class TcpOptions
{
    [Required]
    public string Host { get; set; } = string.Empty;

    [Range(1, 65535)]
    public int Port { get; set; }

    [Range(1, int.MaxValue)]
    public int KeepAliveTimeSeconds { get; set; } = 30;

    [Range(1, int.MaxValue)]
    public int KeepAliveIntervalSeconds { get; set; } = 5;

    [Range(1, int.MaxValue)]
    public int KeepAliveRetryCount { get; set; } = 3;
}
