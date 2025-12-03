using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace NoSQlICTinventory.Models.MySql;

[Table("BorrowRequests")]
public class MySqlBorrowRequest
{
    [Key]
    [MaxLength(50)]
    public string Id { get; set; } = string.Empty;

    [Required]
    [MaxLength(50)]
    public string ProductId { get; set; } = string.Empty;

    [Required]
    [MaxLength(255)]
    public string ProductName { get; set; } = string.Empty;

    [Required]
    [MaxLength(50)]
    public string UserId { get; set; } = string.Empty;

    [Required]
    [MaxLength(255)]
    public string UserEmail { get; set; } = string.Empty;

    [Required]
    [MaxLength(50)]
    public string Status { get; set; } = "pending";

    [Column(TypeName = "TEXT")]
    public string? Reason { get; set; }

    public DateTime RequestedAt { get; set; } = DateTime.UtcNow;

    public DateTime? ProcessedAt { get; set; }

    [MaxLength(255)]
    public string? ProcessedBy { get; set; }

    [Column(TypeName = "TEXT")]
    public string? RejectionReason { get; set; }

    public DateTime? FromDate { get; set; }

    public DateTime? ToDate { get; set; }

    public DateTime? BorrowDate { get; set; }

    public DateTime? DueDate { get; set; }

    public DateTime? ReturnDate { get; set; }

    [MaxLength(500)]
    public string? QrCodeUrl { get; set; }

    // Extension fields
    public DateTime? ExtensionRequestDate { get; set; }

    public DateTime? ExtensionToDate { get; set; }

    [MaxLength(50)]
    public string? ExtensionStatus { get; set; }

    public DateTime? ExtensionApprovedDate { get; set; }

    [MaxLength(255)]
    public string? ExtensionApprovedBy { get; set; }
}










