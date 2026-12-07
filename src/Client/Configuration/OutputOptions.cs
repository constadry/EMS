using System.ComponentModel.DataAnnotations;

namespace Client.Configuration;

public sealed class OutputOptions
{
    [Required]
    public string Path { get; set; } = string.Empty;
}
