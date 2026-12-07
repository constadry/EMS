using System.ComponentModel.DataAnnotations;

namespace Client.Configuration;

public sealed class RetryOptions
{
    [Range(1, int.MaxValue)]
    public int DelayMs { get; set; }
}
