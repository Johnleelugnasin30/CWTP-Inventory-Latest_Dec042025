using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace NoSQlICTinventory.Models.MySql;

[Table("Products")]
public class MySqlProduct
{
    [Key]
    [MaxLength(50)]
    public string Id { get; set; } = string.Empty;

    [Required]
    [MaxLength(255)]
    public string Name { get; set; } = string.Empty;

    [Column(TypeName = "TEXT")]
    public string Description { get; set; } = string.Empty;

    [Required]
    [MaxLength(100)]
    public string Category { get; set; } = string.Empty;

    public int Quantity { get; set; } = 0;

    [Required]
    [MaxLength(50)]
    public string Status { get; set; } = "available";

    [MaxLength(500)]
    public string ImageUrl { get; set; } = string.Empty;

    [MaxLength(500)]
    public string QrUrl { get; set; } = string.Empty;

    [MaxLength(500)]
    public string QrData { get; set; } = string.Empty;

    [MaxLength(255)]
    public string LastUpdatedBy { get; set; } = string.Empty;

    public DateTime LastUpdatedAt { get; set; } = DateTime.UtcNow;

    public bool IsDeleted { get; set; } = false;

    public DateTime? DeletedAt { get; set; }

    [MaxLength(255)]
    public string? DeletedBy { get; set; }
}










