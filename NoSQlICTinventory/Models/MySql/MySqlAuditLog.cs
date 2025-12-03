using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace NoSQlICTinventory.Models.MySql;

[Table("AuditLogs")]
public class MySqlAuditLog
{
    [Key]
    [MaxLength(50)]
    public string Id { get; set; } = string.Empty;

    [Required]
    [MaxLength(50)]
    public string Action { get; set; } = string.Empty; // Create, Update, Delete, Login, etc.

    [Required]
    [MaxLength(50)]
    public string EntityType { get; set; } = string.Empty; // User, Product, BorrowRequest, etc.

    [MaxLength(50)]
    public string? EntityId { get; set; }

    [MaxLength(50)]
    public string? UserId { get; set; }

    [MaxLength(255)]
    public string? UserEmail { get; set; }

    [Column(TypeName = "TEXT")]
    public string? Details { get; set; }

    public DateTime Timestamp { get; set; } = DateTime.UtcNow;

    [MaxLength(50)]
    public string? IpAddress { get; set; }
}










