using System.ComponentModel.DataAnnotations.Schema;

namespace EmakCrm.Api.Models;

[Table("customers")]

public class Customer
{

    [Column("id")]
    public long Id { get; set; }

    [Column("name")]
    public string Name { get; set; } = string.Empty;

    [Column("phone")]
    public string Phone { get; set; } = string.Empty;

    [Column("address")]
    public string? Address { get; set; } = string.Empty;

    [Column("created_at")]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

}