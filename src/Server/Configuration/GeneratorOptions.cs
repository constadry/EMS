using System.ComponentModel.DataAnnotations;

namespace Server.Configuration;

public sealed class GeneratorOptions
{
    [Range(1, int.MaxValue)]
    public int IntervalMs { get; set; }
}
