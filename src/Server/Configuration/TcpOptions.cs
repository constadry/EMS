using System.ComponentModel.DataAnnotations;

namespace Server.Configuration;

public sealed class TcpOptions
{
    [Required]
    public string Address { get; set; } = string.Empty;

    [Range(1, 65535)]
    public int Port { get; set; }

    [Range(1, int.MaxValue)]
    public int AcknowledgmentTimeoutMs { get; set; }
}
