using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace NoSQlICTinventory.Models.MySql;

[Table("QrScanLogs")]
public class MySqlQrScanLog
{
    [Key]
    [MaxLength(50)]
    public string Id { get; set; } = string.Empty;

    [Required]
    [MaxLength(50)]
    public string QrType { get; set; } = string.Empty; // "product", "borrow", "maintenance"

    [Required]
    [MaxLength(50)]
    public string EntityId { get; set; } = string.Empty; // Product ID or Borrow Request ID

    [MaxLength(50)]
    public string? UserId { get; set; }

    [MaxLength(255)]
    public string? UserEmail { get; set; }

    [MaxLength(50)]
    public string? UserRole { get; set; }

    [MaxLength(50)]
    public string? Action { get; set; } // "view", "borrow", "return", "checkin", "checkout"

    [MaxLength(50)]
    public string? IpAddress { get; set; }

    [Column(TypeName = "TEXT")]
    public string? UserAgent { get; set; }

    public DateTime ScannedAt { get; set; } = DateTime.UtcNow;

    public bool IsSuccessful { get; set; } = true;

    [Column(TypeName = "TEXT")]
    public string? ErrorMessage { get; set; }

    [Column(TypeName = "TEXT")]
    public string? Metadata { get; set; } // JSON string for additional context data
}



