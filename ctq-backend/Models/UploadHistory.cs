using System.ComponentModel.DataAnnotations;

namespace CtqApi.Models;

public class UploadHistory
{
    [Key]
    public int Id { get; set; }

    [Required]
    [MaxLength(500)]
    public string Filename { get; set; } = string.Empty;

    [MaxLength(100)]
    public string? UploadedBy { get; set; }

    public int TotalRows { get; set; }

    [MaxLength(50)]
    public string Status { get; set; } = "Processing";

    public DateTime VersionTime { get; set; } = DateTime.UtcNow;

    [MaxLength(1000)]
    public string? FilePath { get; set; }

    [MaxLength(1000)]
    public string? ErrorMessage { get; set; }
}
