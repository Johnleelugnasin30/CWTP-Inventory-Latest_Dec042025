using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace NoSQlICTinventory.Models.MySql;

[Table("LoginHistory")]
public class MySqlLoginHistory
{
    [Key]
    [MaxLength(50)]
    public string Id { get; set; } = string.Empty;

    [Required]
    [MaxLength(50)]
    public string UserId { get; set; } = string.Empty;

    [Required]
    [MaxLength(255)]
    public string Email { get; set; } = string.Empty;

    public DateTime Timestamp { get; set; } = DateTime.UtcNow;

    public DateTime? LogoutTimestamp { get; set; }

    [MaxLength(50)]
    public string IpAddress { get; set; } = string.Empty;
}










